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
    public class WarehouseStorageSpacesController : WarehouseControllerBase
    {
        public WarehouseStorageSpacesController(WarehouseDbContext context) : base(context) { }
#region Storage Spaces

        [HttpGet("GetAllStorageSpaces")]
        public ApiResponse GetAllStorageSpaces(string? search = null, string? spaceType = null, bool? isActive = null)
        {
            var response = new ApiResponse();
            try
            {
                var spaces = _context.WarehouseStorageSpaces.AsNoTracking().AsQueryable();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    search = search.Trim();
                    spaces = spaces.Where(x => x.spaceName!.Contains(search));
                }
                if (!string.IsNullOrWhiteSpace(spaceType))
                {
                    spaceType = spaceType.Trim().ToUpper();
                    spaces = spaces.Where(x => x.spaceType == spaceType);
                }
                if (isActive.HasValue)
                {
                    spaces = spaces.Where(x => x.isActive == isActive.Value);
                }

                var occupied = _context.WarehouseStorageEntries.AsNoTracking()
                    .Where(x => x.entryStatus == "STORED")
                    .GroupBy(x => x.storageSpaceId)
                    .Select(x => new { storageSpaceId = x.Key, occupiedUnits = x.Sum(y => y.occupiedUnits) })
                    .ToList();

                var list = spaces.OrderBy(x => x.spaceName).ToList()
                    .Select(x => new
                    {
                        x.storageSpaceId,
                        x.spaceName,
                        x.spaceType,
                        x.totalUnits,
                        occupiedUnits = occupied.FirstOrDefault(y => y.storageSpaceId == x.storageSpaceId)?.occupiedUnits ?? 0,
                        availableUnits = x.totalUnits - (occupied.FirstOrDefault(y => y.storageSpaceId == x.storageSpaceId)?.occupiedUnits ?? 0),
                        x.pricePerUnitPerDay,
                        x.isActive,
                        x.createdAt
                    }).ToList();

                response.Result = true;
                response.Data = list;
                response.Message = "Storage spaces fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpGet("GetStorageSpaceById")]
        public ApiResponse GetStorageSpaceById(int storageSpaceId)
        {
            var response = new ApiResponse();
            try
            {
                var space = _context.WarehouseStorageSpaces.AsNoTracking()
                    .SingleOrDefault(x => x.storageSpaceId == storageSpaceId);
                if (space == null)
                {
                    response.Result = false;
                    response.Message = "Storage space not found";
                    return response;
                }

                var occupiedUnits = _context.WarehouseStorageEntries.AsNoTracking()
                    .Where(x => x.storageSpaceId == storageSpaceId && x.entryStatus == "STORED")
                    .Sum(x => (int?)x.occupiedUnits) ?? 0;

                response.Result = true;
                response.Data = new
                {
                    space.storageSpaceId,
                    space.spaceName,
                    space.spaceType,
                    space.totalUnits,
                    occupiedUnits,
                    availableUnits = space.totalUnits - occupiedUnits,
                    space.pricePerUnitPerDay,
                    space.isActive,
                    space.createdAt
                };
                response.Message = "Storage space fetched successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPost("AddStorageSpace")]
        public ApiResponse AddStorageSpace([FromBody] WarehouseStorageSpace obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                obj.spaceName = obj.spaceName?.Trim();
                obj.spaceType = obj.spaceType?.Trim().ToUpper();

                if (string.IsNullOrWhiteSpace(obj.spaceName))
                {
                    response.Result = false;
                    response.Message = "Space name is required";
                    return response;
                }
                if (obj.spaceType == null || !IsValidSpaceType(obj.spaceType))
                {
                    response.Result = false;
                    response.Message = "Space type must be GENERAL, COLD_STORAGE, or DRY_STORAGE";
                    return response;
                }
                if (_context.WarehouseStorageSpaces.Any(x => x.spaceName == obj.spaceName))
                {
                    response.Result = false;
                    response.Message = "A storage space with the same name already exists";
                    return response;
                }

                if (!IsWarehouseUser(obj.createdBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in createdBy";
                    return response;
                }

                obj.storageSpaceId = 0;
                obj.isActive = true;
                obj.createdAt = DateTime.UtcNow;
                obj.updatedAt = null;
                obj.updatedBy = null;
                _context.WarehouseStorageSpaces.Add(obj);
                _context.SaveChanges();

                response.Result = true;
                response.Data = obj;
                response.Message = "Storage space created successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpPut("UpdateStorageSpace")]
        public ApiResponse UpdateStorageSpace([FromBody] WarehouseStorageSpace obj)
        {
            if (!ModelState.IsValid)
            {
                return GetValidationError();
            }

            var response = new ApiResponse();
            try
            {
                var space = _context.WarehouseStorageSpaces.SingleOrDefault(x => x.storageSpaceId == obj.storageSpaceId);
                if (space == null)
                {
                    response.Result = false;
                    response.Message = "Storage space not found";
                    return response;
                }

                if (!IsWarehouseUser(obj.updatedBy))
                {
                    response.Result = false;
                    response.Message = "A valid Warehouse user ID is required in updatedBy";
                    return response;
                }

                obj.spaceName = obj.spaceName?.Trim();
                obj.spaceType = obj.spaceType?.Trim().ToUpper();
                if (string.IsNullOrWhiteSpace(obj.spaceName))
                {
                    response.Result = false;
                    response.Message = "Space name is required";
                    return response;
                }
                if (obj.spaceType == null || !IsValidSpaceType(obj.spaceType))
                {
                    response.Result = false;
                    response.Message = "Space type must be GENERAL, COLD_STORAGE, or DRY_STORAGE";
                    return response;
                }
                if (_context.WarehouseStorageSpaces.Any(x => x.storageSpaceId != obj.storageSpaceId && x.spaceName == obj.spaceName))
                {
                    response.Result = false;
                    response.Message = "Another storage space with the same name already exists";
                    return response;
                }

                var occupiedUnits = _context.WarehouseStorageEntries
                    .Where(x => x.storageSpaceId == obj.storageSpaceId && x.entryStatus == "STORED")
                    .Sum(x => (int?)x.occupiedUnits) ?? 0;

                if (obj.totalUnits < occupiedUnits)
                {
                    response.Result = false;
                    response.Message = $"Total units cannot be less than the {occupiedUnits} units currently occupied";
                    return response;
                }
                if (!obj.isActive && occupiedUnits > 0)
                {
                    response.Result = false;
                    response.Message = "Storage space cannot be made inactive while items are stored in it";
                    return response;
                }

                space.spaceName = obj.spaceName;
                space.spaceType = obj.spaceType;
                space.totalUnits = obj.totalUnits;
                space.pricePerUnitPerDay = obj.pricePerUnitPerDay;
                space.isActive = obj.isActive;
                space.updatedAt = DateTime.UtcNow;
                space.updatedBy = obj.updatedBy;
                _context.SaveChanges();

                response.Result = true;
                response.Data = space;
                response.Message = "Storage space updated successfully";
            }
            catch (Exception ex)
            {
                response.Result = false;
                response.Message = getErrorString(ex);
            }
            return response;
        }

        [HttpDelete("DeleteStorageSpace")]
        public ApiResponse DeleteStorageSpace(int storageSpaceId)
        {
            var response = new ApiResponse();
            try
            {
                var space = _context.WarehouseStorageSpaces.SingleOrDefault(x => x.storageSpaceId == storageSpaceId);
                if (space == null)
                {
                    response.Result = false;
                    response.Message = "Storage space not found";
                    return response;
                }
                if (_context.WarehouseStorageEntries.Any(x => x.storageSpaceId == storageSpaceId))
                {
                    response.Result = false;
                    response.Message = "Storage space cannot be deleted because storage records exist. Mark it inactive instead";
                    return response;
                }

                _context.WarehouseStorageSpaces.Remove(space);
                _context.SaveChanges();
                response.Result = true;
                response.Message = "Storage space deleted successfully";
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
