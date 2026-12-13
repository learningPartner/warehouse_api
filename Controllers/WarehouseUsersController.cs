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
    public class WarehouseUsersController : WarehouseControllerBase
    {
        public WarehouseUsersController(WarehouseDbContext context) : base(context) { }
#region Users

        [HttpGet("GetAllUsers")]
        public ApiResponse GetAllUsers()
        {
            var response = new ApiResponse();
            try
            {
                response.Result = true;
                response.Data = _context.UserMasters.AsNoTracking()
                    .Where(x => x.projectName == "Warehouse")
                    .OrderByDescending(x => x.userId)
                    .ToList();
                response.Message = "Users fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("login")]
        public ApiResponse login([FromBody] UserLogin obj)
        {
            var response = new ApiResponse();
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            try
            {
                if (string.IsNullOrWhiteSpace(obj.emailId) || string.IsNullOrWhiteSpace(obj.password))
                {
                    response.Result = false;
                    response.Message = "Email ID and password are required";
                    return response;
                }

                var emailId = obj.emailId.Trim().ToLower();
                var user = _context.UserMasters.SingleOrDefault(x => x.emailId == emailId
                    && x.password == obj.password
                    && x.projectName == "Warehouse");

                if (user == null)
                {
                    response.Result = false;
                    response.Message = "Email ID or password is incorrect";
                    return response;
                }

                response.Result = true;
                response.Data = user;
                response.Message = "User found";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("RegisterUser")]
        public ApiResponse RegisterUser([FromBody] UserMasterView obj)
        {
            var response = new ApiResponse();
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            try
            {
                obj.emailId = obj.emailId?.Trim().ToLower();
                obj.fullName = obj.fullName?.Trim();
                obj.mobileNo = obj.mobileNo?.Trim();

                if (string.IsNullOrWhiteSpace(obj.emailId)
                    || string.IsNullOrWhiteSpace(obj.password)
                    || string.IsNullOrWhiteSpace(obj.fullName)
                    || string.IsNullOrWhiteSpace(obj.mobileNo))
                {
                    response.Result = false;
                    response.Message = "Email ID, password, full name, and mobile number are required";
                    return response;
                }
                if (_context.UserMasters.Count(x => x.projectName == "Warehouse") >= 20)
                {
                    response.Result = false;
                    response.Message = "Maximum 20-user limit reached. Delete an unused user before creating another user";
                    return response;
                }
                if (_context.UserMasters.Any(x => x.projectName == "Warehouse"
                    && (x.emailId == obj.emailId || x.mobileNo == obj.mobileNo)))
                {
                    response.Result = false;
                    response.Message = "A Warehouse user with the same email ID or mobile number already exists";
                    return response;
                }

                var user = new UserMasterNew
                {
                    password = obj.password,
                    emailId = obj.emailId,
                    fullName = obj.fullName,
                    mobileNo = obj.mobileNo,
                    projectName = "Warehouse",
                    createdDate = DateTime.UtcNow
                };

                _context.UserMasters.Add(user);
                _context.SaveChanges();
                response.Result = true;
                response.Data = user;
                response.Message = "Warehouse user created successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("UpdateUser")]
        public ApiResponse UpdateUser([FromBody] UserMasterView obj)
        {
            var response = new ApiResponse();
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            try
            {
                var user = _context.UserMasters.SingleOrDefault(x => x.userId == obj.userId
                    && x.projectName == "Warehouse");
                if (user == null)
                {
                    response.Result = false;
                    response.Message = "Warehouse user not found";
                    return response;
                }

                obj.emailId = obj.emailId?.Trim().ToLower();
                obj.fullName = obj.fullName?.Trim();
                obj.mobileNo = obj.mobileNo?.Trim();

                if (string.IsNullOrWhiteSpace(obj.emailId)
                    || string.IsNullOrWhiteSpace(obj.fullName)
                    || string.IsNullOrWhiteSpace(obj.mobileNo))
                {
                    response.Result = false;
                    response.Message = "Email ID, full name, and mobile number are required";
                    return response;
                }
                if (_context.UserMasters.Any(x => x.userId != obj.userId
                    && x.projectName == "Warehouse"
                    && (x.emailId == obj.emailId || x.mobileNo == obj.mobileNo)))
                {
                    response.Result = false;
                    response.Message = "Another Warehouse user with the same email ID or mobile number already exists";
                    return response;
                }

                user.emailId = obj.emailId;
                user.fullName = obj.fullName;
                user.mobileNo = obj.mobileNo;
                if (!string.IsNullOrWhiteSpace(obj.password))
                {
                    user.password = obj.password;
                }
                _context.SaveChanges();

                response.Result = true;
                response.Data = user;
                response.Message = "Warehouse user updated successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpDelete("DeleteUserByUserId")]
        public ApiResponse DeleteUserByUserId(int userId)
        {
            var response = new ApiResponse();
            try
            {
                var user = _context.UserMasters.SingleOrDefault(x => x.userId == userId
                    && x.projectName == "Warehouse");
                if (user == null)
                {
                    response.Result = false;
                    response.Message = "Warehouse user not found";
                    return response;
                }

                var isReferenced = _context.WarehouseClients.Any(x => x.createdBy == userId || x.updatedBy == userId)
                    || _context.WarehouseStorageSpaces.Any(x => x.createdBy == userId || x.updatedBy == userId)
                    || _context.WarehouseStorageEntries.Any(x => x.createdBy == userId
                        || x.updatedBy == userId || x.checkedOutBy == userId)
                    || _context.WarehousePayments.Any(x => x.createdBy == userId || x.updatedBy == userId);

                if (isReferenced)
                {
                    response.Result = false;
                    response.Message = "User cannot be deleted because warehouse activity is recorded against this user";
                    return response;
                }

                _context.UserMasters.Remove(user);
                _context.SaveChanges();
                response.Result = true;
                response.Message = "Warehouse user deleted successfully";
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
