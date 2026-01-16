using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using Template.Application.Common.Settings;
using Template.Domain.Identity;

namespace Template.Infrastructure.Data.Seed
{
    public class DbSeeder
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly DefaultUsersAndRolesOptions _seedOptions;
        private readonly ILogger<DbSeeder> _logger;
        private readonly IMongoDatabase _database;

        public DbSeeder(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IOptions<DefaultUsersAndRolesOptions> seedOptions,
            ILogger<DbSeeder> logger,
            IMongoDatabase database)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _seedOptions = seedOptions.Value;
            _logger = logger;
            _database = database;
        }

        public async Task SeedAsync()
        {
            try
            {
                // Ensure database and collections exist
                await CreateDbAsync();

                // Seed roles
                await SeedRolesAsync(_seedOptions.Roles);

                // Seed users
                await SeedUsersAsync(_seedOptions.Users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while seeding the database");
                throw;
            }
        }

        private async Task CreateDbAsync()
        {
            // Check connection
            try
            {
                await _database.RunCommandAsync((Command<BsonDocument>)"{ping:1}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not connect to MongoDB. Please check your connection string and ensure the database server is running.");
                throw;
            }

            var collections = await _database.ListCollectionNames().ToListAsync();
            
            if (!collections.Contains("roles"))
            {
                await _database.CreateCollectionAsync("roles");
                _logger.LogInformation("Collection 'roles' created");
            }

            if (!collections.Contains("users"))
            {
                await _database.CreateCollectionAsync("users");
                _logger.LogInformation("Collection 'users' created");
            }
        }

        private async Task SeedRolesAsync(List<string> roles)
        {
            foreach (var roleName in roles)
            {
                if (!await _roleManager.RoleExistsAsync(roleName))
                {
                    var role = new ApplicationRole(roleName);
                    var result = await _roleManager.CreateAsync(role);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation("Role '{RoleName}' created successfully", roleName);
                    }
                    else
                    {
                        _logger.LogError("Failed to create role '{RoleName}': {Errors}",
                            roleName, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
                else
                {
                    _logger.LogInformation("Role '{RoleName}' already exists", roleName);
                }
            }
        }

        private async Task SeedUsersAsync(List<UserSeedOptions> users)
        {
            foreach (var userSeedOptions in users)
            {
                var existingUser = await _userManager.FindByEmailAsync(userSeedOptions.Email);
                if (existingUser == null)
                {
                    var user = new ApplicationUser
                    {
                        UserName = userSeedOptions.Email,
                        Email = userSeedOptions.Email,
                        FullName = userSeedOptions.FullName,
                        EmailConfirmed = true,
                        IsActive = true
                    };

                    var result = await _userManager.CreateAsync(user, userSeedOptions.Password);
                    if (result.Succeeded)
                    {
                        _logger.LogInformation("User '{Email}' created successfully", userSeedOptions.Email);

                        // Assign roles to the user
                        foreach (var roleName in userSeedOptions.Roles)
                        {
                            if (await _roleManager.RoleExistsAsync(roleName))
                            {
                                await _userManager.AddToRoleAsync(user, roleName);
                                _logger.LogInformation("Role '{RoleName}' assigned to user '{Email}'", roleName, userSeedOptions.Email);
                            }
                            else
                            {
                                _logger.LogWarning("Role '{RoleName}' does not exist, cannot assign to user '{Email}'", roleName, userSeedOptions.Email);
                            }
                        }
                    }
                    else
                    {
                        _logger.LogError("Failed to create user '{Email}': {Errors}",
                            userSeedOptions.Email, string.Join(", ", result.Errors.Select(e => e.Description)));
                    }
                }
                else
                {
                    _logger.LogInformation("User '{Email}' already exists", userSeedOptions.Email);
                }
            }
        }
    }
}
