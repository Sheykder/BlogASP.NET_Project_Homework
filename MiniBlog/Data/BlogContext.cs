using Microsoft.EntityFrameworkCore;
using MiniBlog.Models;

namespace MiniBlog.Data;

public class BlogContext : DbContext
{
    public BlogContext(DbContextOptions<BlogContext> options) : base(options) { }

    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Post-Category many-to-many relationship
        modelBuilder.Entity<Post>()
            .HasMany(p => p.Categories)
            .WithMany(c => c.Posts);

        // Seed data
        var categories = new Category[]
        {
            new Category { Id = 1, Name = "Technology", Description = "Tech-related posts" },
            new Category { Id = 2, Name = "Lifestyle", Description = "Lifestyle articles" },
            new Category { Id = 3, Name = "Travel", Description = "Travel experiences" }
        };

        var posts = new Post[]
        {
            new Post 
            { 
                Id = 1, 
                Title = "Getting Started with ASP.NET",
                Slug = "getting-started-with-aspnet",
                Content = "ASP.NET is a powerful framework for building web applications. In this post, we'll explore the basics.",
                CreatedAt = DateTime.UtcNow.AddDays(-5)
            },
            new Post
            {
                Id = 2,
                Title = "Minimal APIs in ASP.NET",
                Slug = "minimal-apis-in-aspnet",
                Content = "Minimal APIs provide a lightweight way to create HTTP endpoints. Let's dive in and see how they work.",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            }
        };

        modelBuilder.Entity<Category>().HasData(categories);
        modelBuilder.Entity<Post>().HasData(posts);

        // Seed the many-to-many relationship
        modelBuilder.Entity<Post>()
            .HasMany(p => p.Categories)
            .WithMany(c => c.Posts)
            .UsingEntity(j => j.HasData(
                new { PostsId = 1, CategoriesId = 1 },
                new { PostsId = 2, CategoriesId = 1 }
            ));
    }
}
