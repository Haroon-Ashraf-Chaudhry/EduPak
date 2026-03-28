using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduSpark.Data;
using EduSpark.Models;

namespace EduSpark.Data
{
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            using (var context = new ApplicationDbContext(
                serviceProvider.GetRequiredService<DbContextOptions<ApplicationDbContext>>()))
            {
                var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                // Create roles if they don't exist
                string[] roleNames = { "Admin", "Instructor", "Student" };
                foreach (var roleName in roleNames)
                {
                    if (!await roleManager.RoleExistsAsync(roleName))
                    {
                        await roleManager.CreateAsync(new IdentityRole(roleName));
                    }
                }

                // Create default admin user if it doesn't exist
                var adminEmail = "admin@eduspark.com";
                var adminUser = await userManager.FindByEmailAsync(adminEmail);
                if (adminUser == null)
                {
                    adminUser = new ApplicationUser
                    {
                        UserName = adminEmail,
                        Email = adminEmail,
                        FullName = "Admin User",
                        EmailConfirmed = true,
                        AvatarUrl = "",
                        Bio = ""
                    };

                    var result = await userManager.CreateAsync(adminUser, "Admin123!");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(adminUser, "Admin");
                    }
                }

                // Create default instructor user if it doesn't exist
                var instructorEmail = "instructor@eduspark.com";
                var instructorUser = await userManager.FindByEmailAsync(instructorEmail);
                if (instructorUser == null)
                {
                    instructorUser = new ApplicationUser
                    {
                        UserName = instructorEmail,
                        Email = instructorEmail,
                        FullName = "John Doe",
                        EmailConfirmed = true,
                        AvatarUrl = "",
                        Bio = ""
                    };

                    var result = await userManager.CreateAsync(instructorUser, "Instructor123!");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(instructorUser, "Instructor");
                    }
                }

                // Create default student user if it doesn't exist
                var studentEmail = "student@eduspark.com";
                var studentUser = await userManager.FindByEmailAsync(studentEmail);
                if (studentUser == null)
                {
                    studentUser = new ApplicationUser
                    {
                        UserName = studentEmail,
                        Email = studentEmail,
                        FullName = "Jane Smith",
                        EmailConfirmed = true,
                        AvatarUrl = "",
                        Bio = ""
                    };

                    var result = await userManager.CreateAsync(studentUser, "Student123!");
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(studentUser, "Student");
                    }
                }

                await context.SaveChangesAsync();
            }
        }
    }
}