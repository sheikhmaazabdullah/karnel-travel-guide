using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using KarnelTravelGuide.Areas.Identity.Data;
using KarnelTravelGuide.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure connection string
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

// Add services
builder.Services.AddDbContext<KarnelTravelGuideContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddIdentity<KarnelTravelGuideUser, IdentityRole>(options =>
{
  options.SignIn.RequireConfirmedAccount = false; // Disabled for testing
  options.Password.RequireDigit = true;
  options.Password.RequiredLength = 6;
  options.Password.RequireNonAlphanumeric = true;
  options.Password.RequireUppercase = true;
  options.Password.RequireLowercase = true;
})
.AddDefaultTokenProviders()
.AddEntityFrameworkStores<KarnelTravelGuideContext>()
.AddDefaultUI();

builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<MockPaymentService>();
builder.Services.AddLogging();

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
  app.UseDeveloperExceptionPage();
}
else
{
  app.UseExceptionHandler("/Home/Error");
  app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// Seed roles and admin user
using (var scope = app.Services.CreateScope())
{
  var services = scope.ServiceProvider;
  try
  {
    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<KarnelTravelGuideUser>>();
    var logger = services.GetRequiredService<ILogger<Program>>();

    string[] roles = { "Admin", "Vendor", "Guider", "Customer" };
    foreach (var role in roles)
    {
      if (!await roleManager.RoleExistsAsync(role))
      {
        var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
        if (!roleResult.Succeeded)
        {
          logger.LogError("Failed to create role {Role}: {Errors}", role, string.Join(", ", roleResult.Errors.Select(e => e.Description)));
          throw new Exception($"Failed to create role {role}");
        }
      }
    }

    var adminUser = new KarnelTravelGuideUser
    {
      UserName = "collabwithmaaz@gmail.com",
      Email = "collabwithmaaz@gmail.com",
      FirstName = "Admin",
      LastName = "User",
      Gender = "Other",
      UserType = "Admin",
      IsApproved = true,
      EmailConfirmed = true
    };
    if (await userManager.FindByEmailAsync(adminUser.Email) == null)
    {
      var result = await userManager.CreateAsync(adminUser, "Admin@123");
      if (result.Succeeded)
      {
        await userManager.AddToRoleAsync(adminUser, "Admin");
        logger.LogInformation("Admin user {Email} created successfully.", adminUser.Email);
      }
      else
      {
        logger.LogError("Failed to create admin user {Email}: {Errors}", adminUser.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
        throw new Exception("Failed to create admin user");
      }
    }
  }
  catch (Exception ex)
  {
    var logger = services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "Error seeding roles or admin user.");
    throw; // Rethrow to halt startup if seeding fails (optional: remove in production)
  }
}

app.Run();
