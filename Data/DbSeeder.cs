using Microsoft.AspNetCore.Identity;

namespace Pharma_Track.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        foreach (var role in new[] { "Pharmacist", "Cashier" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        const string email = "pharmacist@pharmatrack.com";
        if (await userManager.FindByEmailAsync(email) == null)
        {
            // Only needed when the account has to be created (a new database)
            var password = config["Seed:PharmacistPassword"];
            if (string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException(
                    "The first Pharmacist account must be created, but 'Seed:PharmacistPassword' is not set. " +
                    "Add it to appsettings.json (or set the environment variable Seed__PharmacistPassword).");

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Head Pharmacist",
                IsActive = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Could not create the Pharmacist: " + string.Join(" ", result.Errors.Select(e => e.Description)));

            await userManager.AddToRoleAsync(user, "Pharmacist");
        }
    }
}