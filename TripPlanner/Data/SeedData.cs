using Microsoft.AspNetCore.Identity;                                                                                                                                       
using TripPlanner.Models;                                                                                                                                                  
                                                                                                                                                                            
namespace TripPlanner.Data;                                                                                                                                                
                                                                                                                                                                            
public static class SeedData                                                                                                                                               
{                                                                                                                                                                          
    public static async Task InitializeAsync(IServiceProvider services)                                                                                                    
    {                                                                                                                                                                      
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();                                                                                        
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();                                                                                     
        var configuration = services.GetRequiredService<IConfiguration>();                                                                                                 
                                                                                                                                                                                                                                                                                                    
        string[] roles = ["Admin", "Member"];                                                                                                                              
        foreach (var role in roles)                                                                                                                                        
        {                                                                                                                                                                  
            if (!await roleManager.RoleExistsAsync(role))                                                                                                                  
            {                                                                                                                                                              
                await roleManager.CreateAsync(new IdentityRole(role));                                                                                                     
            }                                                                                                                                                              
        }                                                                                                                                                                  
                                                                                                                                                                                                                                                                   
        var adminEmail = configuration["AdminUser:Email"] ?? "admin@tripplanner.ro";                                                                                       
        var adminPassword = configuration["AdminUser:Password"];                                                                                                           
                                                                                                                                                                            
        if (string.IsNullOrWhiteSpace(adminPassword))                                                                                                                      
        {                                                                                                                                                                  
            throw new InvalidOperationException(                                                                                                                           
                "Parola de admin lipsește. Seteaz-o cu: dotnet user-secrets set \"AdminUser:Password\" \"...\"");                                                          
        }                                                                                                                                                                  
                                                                                                                                                                            
        // 3. Creează contul de admin dacă nu există                                                                                                                       
        var adminUser = await userManager.FindByEmailAsync(adminEmail);                                                                                                    
        if (adminUser is null)                                                                                                                                             
        {                                                                                                                                                                  
            adminUser = new ApplicationUser                                                                                                                                
            {                                                                                                                                                              
                UserName = adminEmail,                                                                                                                                     
                Email = adminEmail,                                                                                                                                        
                EmailConfirmed = true,                                                                                                                                     
                FirstName = "Admin",                                                                                                                                       
                LastName = "TripPlanner"                                                                                                                                   
            };                                                                                                                                                             
                                                                                                                                                                            
            var createResult = await userManager.CreateAsync(adminUser, adminPassword);                                                                                    
            if (!createResult.Succeeded)                                                                                                                                   
            {                                                                                                                                                              
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));                                                                            
                throw new InvalidOperationException($"Nu s-a putut crea contul de admin: {errors}");                                                                       
            }                                                                                                                                                              
        }                                                                                                                                                                  
                                                                                                                                                                            
        // 4. Asigură-te că adminul are rolul "Admin"                                                                                                                      
        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))                                                                                                          
        {                                                                                                                                                                  
            await userManager.AddToRoleAsync(adminUser, "Admin");                                                                                                          
        }                                                                                                                                                                  
    }                                                                                                                                                                      
}