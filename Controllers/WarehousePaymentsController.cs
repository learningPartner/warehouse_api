using WarehouseApi.Model;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace WarehouseApi.Controllers
{
    [Route("api/Warehouse" )]
    [ApiController]
    [EnableCors("allowCors" )]
    public class WarehousePaymentsController : WarehouseControllerBase
    {
        public WarehousePaymentsController(WarehouseDbContext context) : base(context) { }
#region Payments

        [HttpGet("GetAllPayments")]
        public ApiResponse GetAllPayments(int? storageEntryId = null, int? clientId = null, string? search = null)
        {
            var response = new ApiResponse();
            try
            {
                var query = from payment in _context.WarehousePayments.AsNoTracking()
                            join entry in _context.WarehouseStorageEntries.AsNoTracking()
                                on payment.storageEntryId equals entry.storageEntryId
                            join client in _context.WarehouseClients.AsNoTracking()
                                on entry.clientId equals client.clientId
                            select new
                            {
                                payment,
                                entry.clientId,
                                client.clientName,
                                entry.itemName
                            };

                if (storageEntryId.HasValue)
                {
                    query = query.Where(x => x.payment.storageEntryId == storageEntryId.Value);
                }
                if (clientId.HasValue)
                {
                    query = query.Where(x => x.clientId == clientId.Value);
                }
                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();
                    query = query.Where(x => x.clientName!.Contains(search)
                        || x.itemName!.Contains(search)
                        || (x.payment.referenceNumber != null && x.payment.referenceNumber.Contains(search)));
                }

                response.Result = true;
                response.Data = query.OrderByDescending(x => x.payment.paymentDate).ToList();
                response.Message = "Payments fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpGet("GetPaymentById")]
        public ApiResponse GetPaymentById(int paymentId)
        {
            var response = new ApiResponse();
            try
            {
                var payment = _context.WarehousePayments.AsNoTracking()
                    .SingleOrDefault(x => x.paymentId == paymentId);
                if (payment == null)
                {
                    response.Result = false;
                    response.Message = "Payment not found";
                    return response;
                }

                response.Result = true;
                response.Data = payment;
                response.Message = "Payment fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("AddPayment")]
        public ApiResponse AddPayment([FromBody] WarehousePayment obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                var entry = _context.WarehouseStorageEntries.AsNoTracking()
                    .SingleOrDefault(x => x.storageEntryId == obj.storageEntryId);
                if (entry == null)
                {
                    response.Result = false;
                    response.Message = "Storage entry not found";
                    return response;
                }

                if (!IsWarehouseUser(obj.createdBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in createdBy";
                    return response;
                }

                obj.paymentMethod = obj.paymentMethod?.Trim().ToUpper();
                if (obj.paymentMethod == null || !IsValidPaymentMethod(obj.paymentMethod))
                {
                    response.Result = false;
                    response.Message = "Payment method must be CASH, CARD, BANK_TRANSFER, UPI, or OTHER";
                    return response;
                }

                var totalCharge = GetStorageCharge(entry);
                var alreadyPaid = _context.WarehousePayments
                    .Where(x => x.storageEntryId == obj.storageEntryId)
                    .Sum(x => (decimal?)x.amount) ?? 0;
                var balanceAmount = totalCharge - alreadyPaid;

                if (balanceAmount <= 0)
                {
                    response.Result = false;
                    response.Message = "This storage entry is already fully paid";
                    return response;
                }
                if (obj.amount > balanceAmount)
                {
                    response.Result = false;
                    response.Message = $"Payment cannot exceed the outstanding balance of {balanceAmount:0.00}";
                    return response;
                }

                obj.paymentId = 0;
                obj.paymentDate = obj.paymentDate == default ? DateTime.UtcNow : obj.paymentDate;
                obj.referenceNumber = obj.referenceNumber?.Trim();
                obj.notes = obj.notes?.Trim();
                obj.createdAt = DateTime.UtcNow;
                obj.updatedAt = null;
                obj.updatedBy = null;
                _context.WarehousePayments.Add(obj);
                _context.SaveChanges();

                response.Result = true;
                response.Data = new
                {
                    payment = obj,
                    totalCharge,
                    totalPaid = alreadyPaid + obj.amount,
                    balanceAmount = balanceAmount - obj.amount
                };
                response.Message = "Payment added successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("UpdatePayment")]
        public ApiResponse UpdatePayment([FromBody] WarehousePayment obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                var payment = _context.WarehousePayments.SingleOrDefault(x => x.paymentId == obj.paymentId);
                if (payment == null)
                {
                    response.Result = false;
                    response.Message = "Payment not found";
                    return response;
                }
                if (!IsWarehouseUser(obj.updatedBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in updatedBy";
                    return response;
                }
                if (obj.storageEntryId != payment.storageEntryId)
                {
                    response.Result = false;
                    response.Message = "The storage entry of an existing payment cannot be changed";
                    return response;
                }

                obj.paymentMethod = obj.paymentMethod?.Trim().ToUpper();
                if (obj.paymentMethod == null || !IsValidPaymentMethod(obj.paymentMethod))
                {
                    response.Result = false;
                    response.Message = "Payment method must be CASH, CARD, BANK_TRANSFER, UPI, or OTHER";
                    return response;
                }

                var entry = _context.WarehouseStorageEntries.AsNoTracking()
                    .Single(x => x.storageEntryId == payment.storageEntryId);
                var totalCharge = GetStorageCharge(entry);
                var otherPayments = _context.WarehousePayments
                    .Where(x => x.storageEntryId == payment.storageEntryId && x.paymentId != payment.paymentId)
                    .Sum(x => (decimal?)x.amount) ?? 0;
                if (otherPayments + obj.amount > totalCharge)
                {
                    response.Result = false;
                    response.Message = $"Payment cannot make the total paid amount exceed {totalCharge:0.00}";
                    return response;
                }

                payment.amount = obj.amount;
                payment.paymentDate = obj.paymentDate == default ? payment.paymentDate : obj.paymentDate;
                payment.paymentMethod = obj.paymentMethod;
                payment.referenceNumber = obj.referenceNumber?.Trim();
                payment.notes = obj.notes?.Trim();
                payment.updatedAt = DateTime.UtcNow;
                payment.updatedBy = obj.updatedBy;
                _context.SaveChanges();

                response.Result = true;
                response.Data = payment;
                response.Message = "Payment updated successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpDelete("DeletePayment")]
        public ApiResponse DeletePayment(int paymentId)
        {
            var response = new ApiResponse();
            try
            {
                var payment = _context.WarehousePayments.SingleOrDefault(x => x.paymentId == paymentId);
                if (payment == null)
                {
                    response.Result = false;
                    response.Message = "Payment not found";
                    return response;
                }

                _context.WarehousePayments.Remove(payment);
                _context.SaveChanges();
                response.Result = true;
                response.Message = "Payment deleted successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        #endregion
    }
}
