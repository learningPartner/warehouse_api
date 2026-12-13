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
    public class WarehouseClientsController : WarehouseControllerBase
    {
        public WarehouseClientsController(WarehouseDbContext context) : base(context) { }
#region Clients

        [HttpGet("GetAllClients")]
        public ApiResponse GetAllClients(string? search = null, bool? isActive = null)
        {
            var response = new ApiResponse();
            try
            {
                var query = _context.WarehouseClients.AsNoTracking().AsQueryable();

                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();
                    query = query.Where(x => x.clientName!.Contains(search)
                        || (x.phoneNumber != null && x.phoneNumber.Contains(search))
                        || (x.emailAddress != null && x.emailAddress.Contains(search)));
                }

                if (isActive.HasValue)
                {
                    query = query.Where(x => x.isActive == isActive.Value);
                }

                response.Result = true;
                response.Data = query.OrderByDescending(x => x.clientId).ToList();
                response.Message = "Clients fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpGet("GetClientById")]
        public ApiResponse GetClientById(int clientId)
        {
            var response = new ApiResponse();
            try
            {
                var client = _context.WarehouseClients.AsNoTracking()
                    .SingleOrDefault(x => x.clientId == clientId);

                if (client == null)
                {
                    response.Result = false;
                    response.Message = "Client not found";
                    return response;
                }

                response.Result = true;
                response.Data = client;
                response.Message = "Client fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("AddClient")]
        public ApiResponse AddClient([FromBody] WarehouseClient obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                obj.clientName = obj.clientName?.Trim();
                obj.emailAddress = string.IsNullOrWhiteSpace(obj.emailAddress) ? null : obj.emailAddress.Trim().ToLower();
                obj.phoneNumber = string.IsNullOrWhiteSpace(obj.phoneNumber) ? null : obj.phoneNumber.Trim();

                if (string.IsNullOrWhiteSpace(obj.clientName))
                {
                    response.Result = false;
                    response.Message = "Client name is required";
                    return response;
                }

                if (obj.emailAddress == null && obj.phoneNumber == null)
                {
                    response.Result = false;
                    response.Message = "Email address or phone number is required";
                    return response;
                }

                var duplicate = _context.WarehouseClients.Any(x =>
                    (obj.emailAddress != null && x.emailAddress == obj.emailAddress)
                    || (obj.phoneNumber != null && x.phoneNumber == obj.phoneNumber));

                if (duplicate)
                {
                    response.Result = false;
                    response.Message = "A client with the same email address or phone number already exists";
                    return response;
                }

                if (!IsWarehouseUser(obj.createdBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in createdBy";
                    return response;
                }

                obj.clientId = 0;
                obj.isActive = true;
                obj.createdAt = DateTime.UtcNow;
                obj.updatedAt = null;
                obj.updatedBy = null;
                _context.WarehouseClients.Add(obj);
                _context.SaveChanges();

                response.Result = true;
                response.Data = obj;
                response.Message = "Client created successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("UpdateClient")]
        public ApiResponse UpdateClient([FromBody] WarehouseClient obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                var client = _context.WarehouseClients.SingleOrDefault(x => x.clientId == obj.clientId);
                if (client == null)
                {
                    response.Result = false;
                    response.Message = "Client not found";
                    return response;
                }

                if (!IsWarehouseUser(obj.updatedBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in updatedBy";
                    return response;
                }

                obj.clientName = obj.clientName?.Trim();
                obj.emailAddress = string.IsNullOrWhiteSpace(obj.emailAddress) ? null : obj.emailAddress.Trim().ToLower();
                obj.phoneNumber = string.IsNullOrWhiteSpace(obj.phoneNumber) ? null : obj.phoneNumber.Trim();

                if (string.IsNullOrWhiteSpace(obj.clientName))
                {
                    response.Result = false;
                    response.Message = "Client name is required";
                    return response;
                }

                if (obj.emailAddress == null && obj.phoneNumber == null)
                {
                    response.Result = false;
                    response.Message = "Email address or phone number is required";
                    return response;
                }

                var duplicate = _context.WarehouseClients.Any(x => x.clientId != obj.clientId
                    && ((obj.emailAddress != null && x.emailAddress == obj.emailAddress)
                        || (obj.phoneNumber != null && x.phoneNumber == obj.phoneNumber)));

                if (duplicate)
                {
                    response.Result = false;
                    response.Message = "Another client with the same email address or phone number already exists";
                    return response;
                }

                client.clientName = obj.clientName;
                client.phoneNumber = obj.phoneNumber;
                client.emailAddress = obj.emailAddress;
                client.clientAddress = obj.clientAddress?.Trim();
                client.isActive = obj.isActive;
                client.updatedAt = DateTime.UtcNow;
                client.updatedBy = obj.updatedBy;
                _context.SaveChanges();

                response.Result = true;
                response.Data = client;
                response.Message = "Client updated successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpDelete("DeleteClient")]
        public ApiResponse DeleteClient(int clientId)
        {
            var response = new ApiResponse();
            try
            {
                var client = _context.WarehouseClients.SingleOrDefault(x => x.clientId == clientId);
                if (client == null)
                {
                    response.Result = false;
                    response.Message = "Client not found";
                    return response;
                }

                if (_context.WarehouseStorageEntries.Any(x => x.clientId == clientId))
                {
                    response.Result = false;
                    response.Message = "Client cannot be deleted because storage records exist. Mark the client inactive instead";
                    return response;
                }

                _context.WarehouseClients.Remove(client);
                _context.SaveChanges();
                response.Result = true;
                response.Message = "Client deleted successfully";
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
