using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace WarehouseApi.Model
{
    [Table("userMaster")]
    public class User
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int userId { get; set; }
        public string? userName { get; set; } // Nullable
        public string? emailId { get; set; } // Nullable
        public string? fullName { get; set; } // Nullable
        public string? role { get; set; } // Nullable
        public DateTime createdDate { get; set; }
        public string? password { get; set; } // Nullable
        public string? projectName { get; set; } // Nullable
        public string? refreshToken { get; set; } // Nullable
        public DateTime? refreshTokenExpiryTime { get; set; } // Nullable
    }

    
    public class UserViewModel
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int userId { get; set; }
        public string? userName { get; set; }
        public string? emailId { get; set; }
        public string? fullName { get; set; }  
        public string? password { get; set; } 
    }
    public class UserViewModelInce
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int userId { get; set; }
        public string? userName { get; set; }
        public string? emailId { get; set; }
        public string? fullName { get; set; }
        public string? password { get; set; }
        public string? role { get; set; }
    }
    public class UserView
    {
        
        public int userId { get; set; } 
        public string? emailId { get; set; }
        public string? fullName { get; set; } 
        public string? password { get; set; } 
    }
    public class LoginUserLeave
    { 
       
        public string? email { get; set; } 
        public string? password { get; set; }
    }
    public class LoginUser
    {

        public string? userName { get; set; }
        public string? password { get; set; }
    }
    [Table("dynamicMaster")]
    public class DynamicMaster
    {
        [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int masterId { get; set; }
        public string? masterFor { get; set; }
        public string? masterName { get; set; }

    }
    public class ApiResponse
    {
        public string? Message { get; set; }
        public bool Result { get; set; }
        public object Data { get; set; }
        public ApiResponse(object data = null, bool result = false, string message = "")
        {
            Result = result;
            Data = data;
            Message = message;
        }
    }
}

