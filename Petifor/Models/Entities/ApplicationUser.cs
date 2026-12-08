using Microsoft.AspNetCore.Identity;

namespace Petifor.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {   
        public required string Name { get; set; }
    }
}
