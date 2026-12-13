using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace WarehouseApi.Model
{
    [Table("userMasterNew")]
    public class UserMasterNew
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int userId { get; set; }
        [Required]
        public string? emailId { get; set; } = string.Empty;
        [Required]
        public string? password { get; set; } = string.Empty;
         
        public Nullable<DateTime> createdDate { get; set; } 
         
        public string? projectName { get; set; } = string.Empty;
        [Required]
        public string? fullName { get; set; } = string.Empty; 
        [Required]
        public string? mobileNo { get; set; } = string.Empty;
        public Nullable<int> extraId { get; set; }

    }

    public class UserMasterView
    { 
        public int userId { get; set; }
        [Required]
        public string? emailId { get; set; } = string.Empty;
        [Required]
        public string? password { get; set; } = string.Empty;  
        [Required]
        public string? fullName { get; set; } = string.Empty;
        [Required]
        public string? mobileNo { get; set; } = string.Empty;

    }
    public class UserMasterViewClient
    {
        public int userId { get; set; }
        [Required]
        public string? emailId { get; set; } = string.Empty;
        [Required]
        public string? password { get; set; } = string.Empty;
        [Required]
        public string? fullName { get; set; } = string.Empty;
        [Required]
        public string? mobileNo { get; set; } = string.Empty;
        public int clientId { get; set; }

    }
    public class UserLogin
    { 
        [Required]
        public string? emailId { get; set; } = string.Empty;
        [Required]
        public string? password { get; set; } = string.Empty; 

    }
}

