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
    public class WarehouseStorageEntriesController : WarehouseControllerBase
    {
        public WarehouseStorageEntriesController(WarehouseDbContext context) : base(context) { }
#region Storage Entries

        [HttpGet("GetAllStorageEntries")]
        public ApiResponse GetAllStorageEntries(string? search = null, string? status = null,
            int? clientId = null, int? storageSpaceId = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var response = new ApiResponse();
            try
            {
                var query = from entry in _context.WarehouseStorageEntries.AsNoTracking()
                            join client in _context.WarehouseClients.AsNoTracking()
                                on entry.clientId equals client.clientId
                            join space in _context.WarehouseStorageSpaces.AsNoTracking()
                                on entry.storageSpaceId equals space.storageSpaceId
                            select new { entry, client.clientName, space.spaceName };

                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();
                    query = query.Where(x => x.entry.itemName!.Contains(search)
                        || x.entry.itemCategory!.Contains(search)
                        || x.clientName!.Contains(search)
                        || x.spaceName!.Contains(search));
                }
                if (!string.IsNullOrWhiteSpace(status))
                {
                    status = status.Trim().ToUpper();
                    query = query.Where(x => x.entry.entryStatus == status);
                }
                if (clientId.HasValue)
                {
                    query = query.Where(x => x.entry.clientId == clientId.Value);
                }
                if (storageSpaceId.HasValue)
                {
                    query = query.Where(x => x.entry.storageSpaceId == storageSpaceId.Value);
                }
                if (fromDate.HasValue)
                {
                    query = query.Where(x => x.entry.checkInDate >= fromDate.Value);
                }
                if (toDate.HasValue)
                {
                    var endDate = toDate.Value.Date.AddDays(1);
                    query = query.Where(x => x.entry.checkInDate < endDate);
                }

                var records = query.OrderByDescending(x => x.entry.storageEntryId).ToList();
                var entryIds = records.Select(x => x.entry.storageEntryId).ToList();
                var paidAmounts = _context.WarehousePayments.AsNoTracking()
                    .Where(x => entryIds.Contains(x.storageEntryId))
                    .GroupBy(x => x.storageEntryId)
                    .Select(x => new { storageEntryId = x.Key, paidAmount = x.Sum(y => y.amount) })
                    .ToDictionary(x => x.storageEntryId, x => x.paidAmount);

                var list = records.Select(x =>
                {
                    var totalCharge = GetStorageCharge(x.entry);
                    var paidAmount = paidAmounts.GetValueOrDefault(x.entry.storageEntryId);
                    return new
                    {
                        x.entry.storageEntryId,
                        x.entry.clientId,
                        x.clientName,
                        x.entry.storageSpaceId,
                        x.spaceName,
                        x.entry.itemName,
                        x.entry.itemCategory,
                        x.entry.quantity,
                        x.entry.quantityUnit,
                        x.entry.occupiedUnits,
                        x.entry.checkInDate,
                        x.entry.checkOutDate,
                        x.entry.expiryDate,
                        x.entry.dailyRate,
                        x.entry.entryStatus,
                        x.entry.notes,
                        billableDays = GetBillableDays(x.entry.checkInDate, x.entry.checkOutDate),
                        totalCharge,
                        paidAmount,
                        balanceAmount = totalCharge - paidAmount
                    };
                }).ToList();

                response.Result = true;
                response.Data = list;
                response.Message = "Storage entries fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpGet("GetStorageEntryById")]
        public ApiResponse GetStorageEntryById(int storageEntryId)
        {
            var response = new ApiResponse();
            try
            {
                var record = (from entry in _context.WarehouseStorageEntries.AsNoTracking()
                              join client in _context.WarehouseClients.AsNoTracking()
                                  on entry.clientId equals client.clientId
                              join space in _context.WarehouseStorageSpaces.AsNoTracking()
                                  on entry.storageSpaceId equals space.storageSpaceId
                              where entry.storageEntryId == storageEntryId
                              select new { entry, client.clientName, space.spaceName }).SingleOrDefault();

                if (record == null)
                {
                    response.Result = false;
                    response.Message = "Storage entry not found";
                    return response;
                }

                var totalCharge = GetStorageCharge(record.entry);
                var paidAmount = _context.WarehousePayments.AsNoTracking()
                    .Where(x => x.storageEntryId == storageEntryId)
                    .Sum(x => (decimal?)x.amount) ?? 0;

                response.Result = true;
                response.Data = new
                {
                    record.entry,
                    record.clientName,
                    record.spaceName,
                    billableDays = GetBillableDays(record.entry.checkInDate, record.entry.checkOutDate),
                    totalCharge,
                    paidAmount,
                    balanceAmount = totalCharge - paidAmount
                };
                response.Message = "Storage entry fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("AddStorageEntry")]
        public ApiResponse AddStorageEntry([FromBody] WarehouseStorageEntry obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                using var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);
                var client = _context.WarehouseClients.SingleOrDefault(x => x.clientId == obj.clientId);
                if (client == null || !client.isActive)
                {
                    response.Result = false;
                    response.Message = "An active client was not found for the supplied client ID";
                    return response;
                }

                if (!IsWarehouseUser(obj.createdBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in createdBy";
                    return response;
                }

                var space = _context.WarehouseStorageSpaces.SingleOrDefault(x => x.storageSpaceId == obj.storageSpaceId);
                if (space == null || !space.isActive)
                {
                    response.Result = false;
                    response.Message = "An active storage space was not found for the supplied storage space ID";
                    return response;
                }

                var occupiedUnits = _context.WarehouseStorageEntries
                    .Where(x => x.storageSpaceId == obj.storageSpaceId && x.entryStatus == "STORED")
                    .Sum(x => (int?)x.occupiedUnits) ?? 0;
                var availableUnits = space.totalUnits - occupiedUnits;

                if (obj.occupiedUnits > availableUnits)
                {
                    response.Result = false;
                    response.Message = availableUnits <= 0
                        ? "This storage space is fully allocated"
                        : $"Only {availableUnits} storage units are available";
                    return response;
                }

                obj.itemName = obj.itemName?.Trim();
                obj.itemCategory = obj.itemCategory?.Trim();
                obj.quantityUnit = obj.quantityUnit?.Trim();
                if (string.IsNullOrWhiteSpace(obj.itemName)
                    || string.IsNullOrWhiteSpace(obj.itemCategory)
                    || string.IsNullOrWhiteSpace(obj.quantityUnit))
                {
                    response.Result = false;
                    response.Message = "Item name, item category, and quantity unit are required";
                    return response;
                }

                obj.storageEntryId = 0;
                obj.checkInDate = obj.checkInDate == default ? DateTime.UtcNow : obj.checkInDate;
                obj.checkOutDate = null;
                obj.dailyRate = space.pricePerUnitPerDay;
                obj.entryStatus = "STORED";
                obj.createdAt = DateTime.UtcNow;
                obj.updatedAt = null;
                obj.updatedBy = null;
                obj.checkedOutBy = null;

                _context.WarehouseStorageEntries.Add(obj);
                _context.SaveChanges();
                transaction.Commit();

                response.Result = true;
                response.Data = obj;
                response.Message = "Items checked into the warehouse successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("UpdateStorageEntry")]
        public ApiResponse UpdateStorageEntry([FromBody] WarehouseStorageEntry obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                using var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);
                var entry = _context.WarehouseStorageEntries.SingleOrDefault(x => x.storageEntryId == obj.storageEntryId);
                if (entry == null)
                {
                    response.Result = false;
                    response.Message = "Storage entry not found";
                    return response;
                }
                if (!IsWarehouseUser(obj.updatedBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in updatedBy";
                    return response;
                }
                if (entry.entryStatus == "CHECKED_OUT")
                {
                    response.Result = false;
                    response.Message = "A checked-out storage entry cannot be modified";
                    return response;
                }
                if (!_context.WarehouseClients.Any(x => x.clientId == obj.clientId && x.isActive))
                {
                    response.Result = false;
                    response.Message = "An active client was not found for the supplied client ID";
                    return response;
                }

                var space = _context.WarehouseStorageSpaces.SingleOrDefault(x => x.storageSpaceId == obj.storageSpaceId);
                if (space == null || !space.isActive)
                {
                    response.Result = false;
                    response.Message = "An active storage space was not found for the supplied storage space ID";
                    return response;
                }

                var otherOccupiedUnits = _context.WarehouseStorageEntries
                    .Where(x => x.storageSpaceId == obj.storageSpaceId
                        && x.entryStatus == "STORED"
                        && x.storageEntryId != obj.storageEntryId)
                    .Sum(x => (int?)x.occupiedUnits) ?? 0;
                var availableUnits = space.totalUnits - otherOccupiedUnits;
                if (obj.occupiedUnits > availableUnits)
                {
                    response.Result = false;
                    response.Message = availableUnits <= 0
                        ? "This storage space is fully allocated"
                        : $"Only {availableUnits} storage units are available";
                    return response;
                }

                obj.itemName = obj.itemName?.Trim();
                obj.itemCategory = obj.itemCategory?.Trim();
                obj.quantityUnit = obj.quantityUnit?.Trim();
                if (string.IsNullOrWhiteSpace(obj.itemName)
                    || string.IsNullOrWhiteSpace(obj.itemCategory)
                    || string.IsNullOrWhiteSpace(obj.quantityUnit))
                {
                    response.Result = false;
                    response.Message = "Item name, item category, and quantity unit are required";
                    return response;
                }

                var spaceChanged = entry.storageSpaceId != obj.storageSpaceId;
                entry.clientId = obj.clientId;
                entry.storageSpaceId = obj.storageSpaceId;
                entry.itemName = obj.itemName;
                entry.itemCategory = obj.itemCategory;
                entry.quantity = obj.quantity;
                entry.quantityUnit = obj.quantityUnit;
                entry.occupiedUnits = obj.occupiedUnits;
                entry.expiryDate = obj.expiryDate;
                entry.notes = obj.notes?.Trim();
                entry.dailyRate = spaceChanged ? space.pricePerUnitPerDay : entry.dailyRate;
                entry.updatedAt = DateTime.UtcNow;
                entry.updatedBy = obj.updatedBy;

                _context.SaveChanges();
                transaction.Commit();
                response.Result = true;
                response.Data = entry;
                response.Message = "Storage entry updated successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("CheckOutStorageEntry")]
        public ApiResponse CheckOutStorageEntry(int storageEntryId, int checkedOutBy, DateTime? checkOutDate = null)
        {
            var response = new ApiResponse();
            try
            {
                var entry = _context.WarehouseStorageEntries.SingleOrDefault(x => x.storageEntryId == storageEntryId);
                if (entry == null)
                {
                    response.Result = false;
                    response.Message = "Storage entry not found";
                    return response;
                }
                if (entry.entryStatus == "CHECKED_OUT")
                {
                    response.Result = false;
                    response.Message = "This storage entry is already checked out";
                    return response;
                }
                if (!IsWarehouseUser(checkedOutBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in checkedOutBy";
                    return response;
                }

                var actualCheckOutDate = checkOutDate ?? DateTime.UtcNow;
                if (actualCheckOutDate < entry.checkInDate)
                {
                    response.Result = false;
                    response.Message = "Check-out date cannot be earlier than check-in date";
                    return response;
                }

                entry.checkOutDate = actualCheckOutDate;
                entry.entryStatus = "CHECKED_OUT";
                entry.updatedAt = DateTime.UtcNow;
                entry.updatedBy = checkedOutBy;
                entry.checkedOutBy = checkedOutBy;
                _context.SaveChanges();

                var totalCharge = GetStorageCharge(entry);
                var paidAmount = _context.WarehousePayments
                    .Where(x => x.storageEntryId == storageEntryId)
                    .Sum(x => (decimal?)x.amount) ?? 0;

                response.Result = true;
                response.Data = new
                {
                    entry,
                    billableDays = GetBillableDays(entry.checkInDate, entry.checkOutDate),
                    totalCharge,
                    paidAmount,
                    balanceAmount = totalCharge - paidAmount
                };
                response.Message = "Items checked out successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpDelete("DeleteStorageEntry")]
        public ApiResponse DeleteStorageEntry(int storageEntryId)
        {
            var response = new ApiResponse();
            try
            {
                var entry = _context.WarehouseStorageEntries.SingleOrDefault(x => x.storageEntryId == storageEntryId);
                if (entry == null)
                {
                    response.Result = false;
                    response.Message = "Storage entry not found";
                    return response;
                }
                if (_context.WarehousePayments.Any(x => x.storageEntryId == storageEntryId))
                {
                    response.Result = false;
                    response.Message = "Storage entry cannot be deleted because payment records exist";
                    return response;
                }

                _context.WarehouseStorageEntries.Remove(entry);
                _context.SaveChanges();
                response.Result = true;
                response.Message = "Storage entry deleted successfully";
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
