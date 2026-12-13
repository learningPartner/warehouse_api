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
    public class WarehouseDashboardController : WarehouseControllerBase
    {
        public WarehouseDashboardController(WarehouseDbContext context) : base(context) { }
#region Dashboard

        [HttpGet("GetDashboard")]
        public ApiResponse GetDashboard()
        {
            var response = new ApiResponse();
            try
            {
                var spaces = _context.WarehouseStorageSpaces.AsNoTracking().ToList();
                var entries = _context.WarehouseStorageEntries.AsNoTracking().ToList();
                var payments = _context.WarehousePayments.AsNoTracking().ToList();
                var activeEntries = entries.Where(x => x.entryStatus == "STORED").ToList();
                var totalUnits = spaces.Where(x => x.isActive).Sum(x => x.totalUnits);
                var occupiedUnits = activeEntries.Sum(x => x.occupiedUnits);
                var totalCharge = entries.Sum(GetStorageCharge);
                var totalPaid = payments.Sum(x => x.amount);
                var today = DateTime.UtcNow.Date;
                var expiryLimit = today.AddDays(7);

                response.Result = true;
                response.Data = new
                {
                    totalClients = _context.WarehouseClients.Count(),
                    activeClients = _context.WarehouseClients.Count(x => x.isActive),
                    totalStorageSpaces = spaces.Count,
                    activeStorageSpaces = spaces.Count(x => x.isActive),
                    totalUnits,
                    occupiedUnits,
                    availableUnits = totalUnits - occupiedUnits,
                    activeStorageEntries = activeEntries.Count,
                    checkedOutEntries = entries.Count(x => x.entryStatus == "CHECKED_OUT"),
                    itemsExpiringInSevenDays = activeEntries.Count(x => x.expiryDate.HasValue
                        && x.expiryDate.Value.Date >= today
                        && x.expiryDate.Value.Date <= expiryLimit),
                    totalCharge,
                    totalPaid,
                    totalOutstanding = totalCharge - totalPaid
                };
                response.Message = "Dashboard fetched successfully";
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
