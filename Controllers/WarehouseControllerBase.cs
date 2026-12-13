using WarehouseApi.Model;
using Microsoft.AspNetCore.Mvc;

namespace WarehouseApi.Controllers;

public abstract class WarehouseControllerBase : ControllerBase
{
    protected readonly WarehouseDbContext _context;
    protected WarehouseControllerBase(WarehouseDbContext context) => _context = context;

    [NonAction]
    public string getErrorString(Exception ex)
    {
        var currentException = ex;
        while (currentException.InnerException != null) currentException = currentException.InnerException;
        return currentException.Message;
    }

    [NonAction]
    protected ApiResponse GetValidationError()
    {
        var errors = ModelState.Values.SelectMany(x => x.Errors)
            .Select(x => string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Invalid request data" : x.ErrorMessage).ToList();
        return new ApiResponse(errors, false, "Validation Error");
    }

    [NonAction]
    protected static int GetBillableDays(DateTime checkInDate, DateTime? checkOutDate)
    {
        var endDate = checkOutDate ?? DateTime.UtcNow;
        return Math.Max(1, (int)Math.Ceiling((endDate - checkInDate).TotalDays));
    }

    [NonAction]
    protected static decimal GetStorageCharge(WarehouseStorageEntry entry) => GetBillableDays(entry.checkInDate, entry.checkOutDate) * entry.occupiedUnits * entry.dailyRate;

    [NonAction]
    protected static bool IsValidSpaceType(string spaceType) => spaceType == "GENERAL" || spaceType == "COLD_STORAGE" || spaceType == "DRY_STORAGE";

    [NonAction]
    protected static bool IsValidPaymentMethod(string paymentMethod) => paymentMethod == "CASH" || paymentMethod == "CARD" || paymentMethod == "BANK_TRANSFER" || paymentMethod == "UPI" || paymentMethod == "OTHER";

    [NonAction]
    protected bool IsWarehouseUser(int? userId) => userId.HasValue && userId.Value > 0 && _context.UserMasters.Any(x => x.userId == userId.Value && x.projectName == "Warehouse");
}
