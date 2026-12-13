using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WarehouseApi.Model
{
    public class WarehouseDbContext : DbContext
    {
        public WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : base(options)
        {
        }

        public DbSet<WarehouseClient> WarehouseClients { get; set; }
        public DbSet<WarehouseStorageSpace> WarehouseStorageSpaces { get; set; }
        public DbSet<WarehouseStorageEntry> WarehouseStorageEntries { get; set; }
        public DbSet<WarehousePayment> WarehousePayments { get; set; }
        public DbSet<UserMasterNew> UserMasters { get; set; }
    }

    [Table("warehouse_clients")]
    public class WarehouseClient
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("client_id")]
        public int clientId { get; set; }

        [Required]
        [MaxLength(150)]
        [Column("client_name")]
        public string? clientName { get; set; }

        [MaxLength(30)]
        [Column("phone_number")]
        public string? phoneNumber { get; set; }

        [MaxLength(255)]
        [EmailAddress]
        [Column("email_address")]
        public string? emailAddress { get; set; }

        [MaxLength(500)]
        [Column("client_address")]
        public string? clientAddress { get; set; }

        [Column("is_active")]
        public bool isActive { get; set; } = true;

        [Column("created_at")]
        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        [Column("created_by")]
        public int? createdBy { get; set; }

        [Column("updated_at")]
        public DateTime? updatedAt { get; set; }

        [Column("updated_by")]
        public int? updatedBy { get; set; }
    }

    [Table("warehouse_storage_spaces")]
    public class WarehouseStorageSpace
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("storage_space_id")]
        public int storageSpaceId { get; set; }

        [Required]
        [MaxLength(100)]
        [Column("space_name")]
        public string? spaceName { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("space_type")]
        public string? spaceType { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Total units must be greater than zero")]
        [Column("total_units")]
        public int totalUnits { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Price cannot be negative")]
        [Column("price_per_unit_per_day", TypeName = "decimal(18,2)")]
        public decimal pricePerUnitPerDay { get; set; }

        [Column("is_active")]
        public bool isActive { get; set; } = true;

        [Column("created_at")]
        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        [Column("created_by")]
        public int? createdBy { get; set; }

        [Column("updated_at")]
        public DateTime? updatedAt { get; set; }

        [Column("updated_by")]
        public int? updatedBy { get; set; }
    }

    [Table("warehouse_storage_entries")]
    public class WarehouseStorageEntry
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("storage_entry_id")]
        public int storageEntryId { get; set; }

        [Required]
        [Column("client_id")]
        public int clientId { get; set; }

        [Required]
        [Column("storage_space_id")]
        public int storageSpaceId { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("item_name")]
        public string? itemName { get; set; }

        [Required]
        [MaxLength(50)]
        [Column("item_category")]
        public string? itemCategory { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Quantity must be greater than zero")]
        [Column("quantity", TypeName = "decimal(18,2)")]
        public decimal quantity { get; set; }

        [Required]
        [MaxLength(30)]
        [Column("quantity_unit")]
        public string? quantityUnit { get; set; }

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Occupied units must be greater than zero")]
        [Column("occupied_units")]
        public int occupiedUnits { get; set; }

        [Column("check_in_date")]
        public DateTime checkInDate { get; set; } = DateTime.UtcNow;

        [Column("check_out_date")]
        public DateTime? checkOutDate { get; set; }

        [Column("expiry_date", TypeName = "date")]
        public DateTime? expiryDate { get; set; }

        [Required]
        [Range(0, double.MaxValue, ErrorMessage = "Daily rate cannot be negative")]
        [Column("daily_rate", TypeName = "decimal(18,2)")]
        public decimal dailyRate { get; set; }

        [Required]
        [MaxLength(20)]
        [Column("entry_status")]
        public string? entryStatus { get; set; } = "STORED";

        [MaxLength(1000)]
        [Column("notes")]
        public string? notes { get; set; }

        [Column("created_at")]
        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        [Column("created_by")]
        public int? createdBy { get; set; }

        [Column("updated_at")]
        public DateTime? updatedAt { get; set; }

        [Column("updated_by")]
        public int? updatedBy { get; set; }

        [Column("checked_out_by")]
        public int? checkedOutBy { get; set; }
    }

    [Table("warehouse_payments")]
    public class WarehousePayment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("payment_id")]
        public int paymentId { get; set; }

        [Required]
        [Column("storage_entry_id")]
        public int storageEntryId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Payment amount must be greater than zero")]
        [Column("amount", TypeName = "decimal(18,2)")]
        public decimal amount { get; set; }

        [Column("payment_date")]
        public DateTime paymentDate { get; set; } = DateTime.UtcNow;

        [Required]
        [MaxLength(30)]
        [Column("payment_method")]
        public string? paymentMethod { get; set; }

        [MaxLength(100)]
        [Column("reference_number")]
        public string? referenceNumber { get; set; }

        [MaxLength(500)]
        [Column("notes")]
        public string? notes { get; set; }

        [Column("created_at")]
        public DateTime createdAt { get; set; } = DateTime.UtcNow;

        [Column("created_by")]
        public int? createdBy { get; set; }

        [Column("updated_at")]
        public DateTime? updatedAt { get; set; }

        [Column("updated_by")]
        public int? updatedBy { get; set; }
    }
}

