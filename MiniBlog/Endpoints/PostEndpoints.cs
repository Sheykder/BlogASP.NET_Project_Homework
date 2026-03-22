using Microsoft.EntityFrameworkCore;
using MiniBlog.Data;
using MiniBlog.Models;

namespace MiniBlog.Endpoints;

public static class PostEndpoints
{
    public static void MapPostEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/posts")
            .WithTags("Posts");

        group.MapGet("/", GetAllPosts)
            .WithName("GetPosts")
            .WithOpenApi()
            .Produces<List<PostDto>>();

        group.MapGet("/{id}", GetPostById)
            .WithName("GetPostById")
            .WithOpenApi();

        group.MapGet("/slug/{slug}", GetPostBySlug)
            .WithName("GetPostBySlug")
            .WithOpenApi();

        group.MapGet("/category/{categoryName}", GetPostsByCategory)
            .WithName("GetPostsByCategory")
            .WithOpenApi();

        group.MapGet("/add", GetAddPostForm)
            .WithName("GetAddPostForm")
            .WithOpenApi();

        group.MapPost("/add", AddPost)
            .WithName("AddPost")
            .WithOpenApi()
            .Accepts<IFormCollection>("multipart/form-data");

        group.MapGet("/edit/{id}", GetEditPostForm)
            .WithName("GetEditPostForm")
            .WithOpenApi();

        group.MapPost("/edit/{id}", EditPost)
            .WithName("EditPost")
            .WithOpenApi()
            .Accepts<IFormCollection>("multipart/form-data");

        group.MapGet("/delete", GetDeletePostList)
            .WithName("GetDeletePostList")
            .WithOpenApi();

        group.MapPost("/delete/{id}", DeletePost)
            .WithName("DeletePost")
            .WithOpenApi();

        group.MapGet("/search", SearchPosts)
            .WithName("SearchPosts")
            .WithOpenApi();
    }

    private static async Task<IResult> GetAllPosts(BlogContext db, int page = 1, int pageSize = 10)
    {
        var posts = await db.Posts
            .Include(p => p.Categories)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PostDto
            {
                Id = p.Id,
                Title = p.Title,
                Slug = p.Slug,
                Content = p.Content,
                ImagePath = p.ImagePath,
                CreatedAt = p.CreatedAt,
                Categories = p.Categories.Select(c => c.Name).ToList()
            })
            .ToListAsync();

        return Results.Ok(posts);
    }

    private static async Task<IResult> GetPostById(BlogContext db, int id)
    {
        var post = await db.Posts
            .Include(p => p.Categories)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null)
            return Results.NotFound(new { message = "Post not found" });

        return Results.Ok(new PostDto
        {
            Id = post.Id,
            Title = post.Title,
            Slug = post.Slug,
            Content = post.Content,
            ImagePath = post.ImagePath,
            CreatedAt = post.CreatedAt,
            Categories = post.Categories.Select(c => c.Name).ToList()
        });
    }

    private static async Task<IResult> GetPostBySlug(BlogContext db, string slug)
    {
        var post = await db.Posts
            .Include(p => p.Categories)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        if (post == null)
            return Results.NotFound(new { message = "Post not found" });

        return Results.Ok(new PostDto
        {
            Id = post.Id,
            Title = post.Title,
            Slug = post.Slug,
            Content = post.Content,
            ImagePath = post.ImagePath,
            CreatedAt = post.CreatedAt,
            Categories = post.Categories.Select(c => c.Name).ToList()
        });
    }

    private static async Task<IResult> GetPostsByCategory(BlogContext db, string categoryName)
    {
        var posts = await db.Posts
            .Include(p => p.Categories)
            .Where(p => p.Categories.Any(c => c.Name.ToLower() == categoryName.ToLower()))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostDto
            {
                Id = p.Id,
                Title = p.Title,
                Slug = p.Slug,
                Content = p.Content,
                ImagePath = p.ImagePath,
                CreatedAt = p.CreatedAt,
                Categories = p.Categories.Select(c => c.Name).ToList()
            })
            .ToListAsync();

        if (!posts.Any())
            return Results.NotFound(new { message = $"No posts found for category: {categoryName}" });

        return Results.Ok(posts);
    }

    private static IResult GetAddPostForm()
    {
        return Results.Content(GetAddPostHtml(), "text/html");
    }

    private static async Task<IResult> AddPost(BlogContext db, IFormCollection form, IWebHostEnvironment env)
    {
        try
        {
            var title = form["title"].ToString();
            var slug = form["slug"].ToString();
            var content = form["content"].ToString();
            var categoryIds = form["categories"].ToString().Split(',', System.StringSplitOptions.RemoveEmptyEntries);

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(content))
                return Results.BadRequest(new { error = "Title, slug, and content are required" });

            if (await db.Posts.AnyAsync(p => p.Slug.ToLower() == slug.ToLower()))
                return Results.BadRequest(new { error = "Slug already exists" });

            var post = new Post
            {
                Title = title,
                Slug = slug.ToLower().Replace(" ", "-"),
                Content = content,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var imageFile = form.Files.GetFile("image");
            if (imageFile != null && imageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = Path.GetRandomFileName() + Path.GetExtension(imageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                post.ImagePath = $"/uploads/{fileName}";
            }

            if (categoryIds.Length > 0)
            {
                var categories = await db.Categories
                    .Where(c => categoryIds.Contains(c.Id.ToString()))
                    .ToListAsync();
                post.Categories = categories;
            }

            db.Posts.Add(post);
            await db.SaveChangesAsync();

            return Results.Created($"/posts/{post.Id}", new { message = "Post created successfully", postId = post.Id });
        }
        catch (Exception ex)
        {
            return Results.StatusCode(500);
        }
    }

    private static async Task<IResult> GetEditPostForm(BlogContext db, int id)
    {
        var post = await db.Posts.Include(p => p.Categories).FirstOrDefaultAsync(p => p.Id == id);
        if (post == null)
            return Results.NotFound(new { message = "Post not found" });

        var categories = await db.Categories.ToListAsync();
        return Results.Content(GetEditPostHtml(post, categories), "text/html");
    }

    private static async Task<IResult> EditPost(BlogContext db, int id, IFormCollection form, IWebHostEnvironment env)
    {
        try
        {
            var post = await db.Posts.Include(p => p.Categories).FirstOrDefaultAsync(p => p.Id == id);
            if (post == null)
                return Results.NotFound(new { message = "Post not found" });

            post.Title = form["title"].ToString();
            post.Slug = form["slug"].ToString().ToLower().Replace(" ", "-");
            post.Content = form["content"].ToString();
            post.UpdatedAt = DateTime.UtcNow;

            var imageFile = form.Files.GetFile("image");
            if (imageFile != null && imageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(env.WebRootPath, "uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileName = Path.GetRandomFileName() + Path.GetExtension(imageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                post.ImagePath = $"/uploads/{fileName}";
            }

            post.Categories.Clear();
            var categoryIds = form["categories"].ToString().Split(',', System.StringSplitOptions.RemoveEmptyEntries);
            if (categoryIds.Length > 0)
            {
                var categories = await db.Categories
                    .Where(c => categoryIds.Contains(c.Id.ToString()))
                    .ToListAsync();
                foreach (var category in categories)
                {
                    post.Categories.Add(category);
                }
            }

            db.Posts.Update(post);
            await db.SaveChangesAsync();

            return Results.Ok(new { message = "Post updated successfully" });
        }
        catch (Exception)
        {
            return Results.StatusCode(500);
        }
    }

    private static async Task<IResult> GetDeletePostList(BlogContext db)
    {
        var posts = await db.Posts
            .Include(p => p.Categories)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Results.Content(GetDeletePostListHtml(posts), "text/html");
    }

    private static async Task<IResult> DeletePost(BlogContext db, int id)
    {
        var post = await db.Posts.FindAsync(id);
        if (post == null)
            return Results.NotFound(new { message = "Post not found" });

        db.Posts.Remove(post);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Post deleted successfully" });
    }

    private static async Task<IResult> SearchPosts(BlogContext db, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return Results.BadRequest(new { error = "Search query is required" });

        var posts = await db.Posts
            .Include(p => p.Categories)
            .Where(p => p.Title.ToLower().Contains(search.ToLower()) ||
                       p.Content.ToLower().Contains(search.ToLower()))
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostDto
            {
                Id = p.Id,
                Title = p.Title,
                Slug = p.Slug,
                Content = p.Content,
                ImagePath = p.ImagePath,
                CreatedAt = p.CreatedAt,
                Categories = p.Categories.Select(c => c.Name).ToList()
            })
            .ToListAsync();

        return Results.Ok(posts);
    }

    private static string GetAddPostHtml() =>
        @"<!DOCTYPE html>
<html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Add Post</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Add New Post</h1><form id=""addPostForm"" enctype=""multipart/form-data""><div class=""mb-3""><label for=""title"" class=""form-label"">Title</label><input type=""text"" class=""form-control"" id=""title"" name=""title"" required></div><div class=""mb-3""><label for=""slug"" class=""form-label"">Slug</label><input type=""text"" class=""form-control"" id=""slug"" name=""slug"" required></div><div class=""mb-3""><label for=""content"" class=""form-label"">Content</label><textarea class=""form-control"" id=""content"" name=""content"" rows=""5"" required></textarea></div><div class=""mb-3""><label for=""image"" class=""form-label"">Image</label><input type=""file"" class=""form-control"" id=""image"" name=""image"" accept=""image/*""></div><div class=""mb-3""><label for=""categories"" class=""form-label"">Categories</label><div id=""categoriesContainer""></div></div><button type=""submit"" class=""btn btn-primary"">Add Post</button><a href=""/"" class=""btn btn-secondary"">Cancel</a></form></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>fetch('/categories').then(r => r.json()).then(data => {const container = document.getElementById('categoriesContainer');data.forEach(cat => {const div = document.createElement('div');div.className = 'form-check';div.innerHTML = `<input class=""form-check-input"" type=""checkbox"" value=""${cat.id}"" id=""cat_${cat.id}"" name=""categories""><label class=""form-check-label"" for=""cat_${cat.id}"">${cat.name}</label>`;container.appendChild(div);});});document.getElementById('addPostForm').addEventListener('submit', async (e) => {e.preventDefault();const formData = new FormData(this);const selectedCats = Array.from(document.querySelectorAll('input[name=""categories""]:checked')).map(c => c.value);formData.set('categories', selectedCats.join(','));const res = await fetch('/posts/add', { method: 'POST', body: formData });if (res.ok) {alert('Post added successfully!');window.location.href = '/';} else {const error = await res.json();alert('Error: ' + error.error);}});
</script></body></html>";

    private static string GetEditPostHtml(Post post, List<Category> categories)
    {
        var categoryCheckboxes = string.Join("", categories.Select(c =>
            $@"<div class=""form-check""><input class=""form-check-input"" type=""checkbox"" value=""{c.Id}"" id=""cat_{c.Id}"" name=""categories"" {(post.Categories.Any(pc => pc.Id == c.Id) ? "checked" : "")}><label class=""form-check-label"" for=""cat_{c.Id}"">{c.Name}</label></div>"
        ));

        return $@"<!DOCTYPE html><html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Edit Post</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Edit Post</h1><form id=""editPostForm"" enctype=""multipart/form-data""><div class=""mb-3""><label for=""title"" class=""form-label"">Title</label><input type=""text"" class=""form-control"" id=""title"" name=""title"" value=""{post.Title}"" required></div><div class=""mb-3""><label for=""slug"" class=""form-label"">Slug</label><input type=""text"" class=""form-control"" id=""slug"" name=""slug"" value=""{post.Slug}"" required></div><div class=""mb-3""><label for=""content"" class=""form-label"">Content</label><textarea class=""form-control"" id=""content"" name=""content"" rows=""5"" required>{post.Content}</textarea></div><div class=""mb-3""><label for=""image"" class=""form-label"">Image</label>{(string.IsNullOrEmpty(post.ImagePath) ? "" : $@"<div class=""mb-2""><img src=""{post.ImagePath}"" class=""img-thumbnail"" style=""max-width: 200px;""></div>")}<input type=""file"" class=""form-control"" id=""image"" name=""image"" accept=""image/*""></div><div class=""mb-3""><label class=""form-label"">Categories</label>{categoryCheckboxes}</div><button type=""submit"" class=""btn btn-primary"">Update Post</button><a href=""/"" class=""btn btn-secondary"">Cancel</a></form></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>document.getElementById('editPostForm').addEventListener('submit', async (e) => {{e.preventDefault();const formData = new FormData(this);const selectedCats = Array.from(document.querySelectorAll('input[name=""categories""]:checked')).map(c => c.value);formData.set('categories', selectedCats.join(','));const res = await fetch('/posts/edit/{post.Id}', {{ method: 'POST', body: formData }});if (res.ok) {{alert('Post updated successfully!');window.location.href = '/';}} else {{const error = await res.json();alert('Error: ' + error.error);}}}});
</script></body></html>";
    }

    private static string GetDeletePostListHtml(List<Post> posts)
    {
        var postsHtml = string.Join("", posts.Select(p =>
            $@"<tr><td>{p.Title}</td><td>{p.CreatedAt:yyyy-MM-dd}</td><td><button class=""btn btn-sm btn-danger"" onclick=""deletePost({p.Id})"">Delete</button></td></tr>"
        ));

        return $@"<!DOCTYPE html><html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Delete Posts</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Delete Posts</h1><table class=""table table-striped""><thead><tr><th>Title</th><th>Created</th><th>Action</th></tr></thead><tbody>{postsHtml}</tbody></table><a href=""/"" class=""btn btn-secondary"">Back</a></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>async function deletePost(id) {{if (confirm('Are you sure?')) {{const res = await fetch(`/posts/delete/${{id}}`, {{ method: 'POST' }});if (res.ok) {{alert('Post deleted!');window.location.reload();}}}}}}
</script></body></html>";
    }
}

public class PostDto
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImagePath { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<string> Categories { get; set; } = [];
}
