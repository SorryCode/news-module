using Microsoft.AspNetCore.Identity;

namespace NewsModule.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
}
