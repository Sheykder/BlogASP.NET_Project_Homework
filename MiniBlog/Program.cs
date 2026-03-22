using Microsoft.EntityFrameworkCore;
using MiniBlog.Data;
using MiniBlog.Endpoints;

var builder = WebApplicationBuilder.CreateBuilder(args);

// Add services
builder.Services.AddDbContext<BlogContext>(options =>
    options.UseSqlite("Data Source=blog.db"));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
var app = builder.Build();

// Configure middleware
app.UseStaticFiles();
app.UseRouting();

// Migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BlogContext>();
    db.Database.EnsureCreated();
}

// Map endpoints
app.MapPostEndpoints();
app.MapCategoryEndpoints();

// Index/Home page
app.MapGet("/", GetIndexPage);
app.MapGet("/about", GetAboutPage);

async Task<IResult> GetIndexPage(BlogContext db)
{
    var posts = await db.Posts
        .Include(p => p.Categories)
        .OrderByDescending(p => p.CreatedAt)
        .ToListAsync();

    var postsHtml = string.Join("", posts.Select(p =>
        $@"<div class=""col-md-4 mb-4"">
            <div class=""card h-100"">
                {(string.IsNullOrEmpty(p.ImagePath) ? "" : $@"<img src=""{p.ImagePath}"" class=""card-img-top"" alt=""{p.Title}"">")}
                <div class=""card-body"">
                    <h5 class=""card-title"">{p.Title}</h5>
                    <p class=""card-text"">{p.Content.Substring(0, Math.Min(100, p.Content.Length))}...</p>
                    <div class=""mb-2"">
                        {string.Join("", p.Categories.Select(c => $@"<span class=""badge bg-secondary"">{c.Name}</span> "))}
                    </div>
                </div>
                <div class=""card-footer"">
                    <small class=""text-muted"">{p.CreatedAt:yyyy-MM-dd}</small>
                </div>
            </div>
        </div>"
    ));

    var html = $@"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>MiniBlog</title>
    <link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet"">
    <link rel=""stylesheet"" href=""/css/style.css"">
</head>
<body>
    <nav class=""navbar navbar-expand-lg navbar-dark bg-dark"">
        <div class=""container"">
            <a class=""navbar-brand"" href=""/"">MiniBlog</a>
            <button class=""navbar-toggler"" type=""button"" data-bs-toggle=""collapse"" data-bs-target=""#navbarNav"">
                <span class=""navbar-toggler-icon""></span>
            </button>
            <div class=""collapse navbar-collapse"" id=""navbarNav"">
                <ul class=""navbar-nav ms-auto"">
                    <li class=""nav-item""><a class=""nav-link"" href=""/"">Home</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/categories"">Categories</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/posts/add"">Add Post</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/categories/add"">Add Category</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/posts/delete"">Delete Post</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/categories/delete"">Delete Category</a></li>
                    <li class=""nav-item""><a class=""nav-link"" href=""/about"">About</a></li>
                </ul>
            </div>
        </div>
    </nav>

    <div class=""container mt-5"">
        <h1>Welcome to MiniBlog</h1>
        <p class=""lead"">Discover amazing posts on various topics</p>

        <div class=""mb-4"">
            <div class=""input-group"">
                <input type=""text"" class=""form-control"" id=""searchInput"" placeholder=""Search posts..."">
                <button class=""btn btn-outline-secondary"" type=""button"" onclick=""searchPosts()"">Search</button>
            </div>
        </div>

        <div class=""row"" id=""postsContainer"">
            {postsHtml}
        </div>
    </div>

    <footer class=""bg-dark text-white mt-5 py-4"">
        <div class=""container text-center"">
            <p>&copy; 2024 MiniBlog. All rights reserved.</p>
        </div>
    </footer>

    <script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script>
    <script>
        async function searchPosts() {{
            const query = document.getElementById('searchInput').value;
            if (!query) return;
            
            const res = await fetch(`/posts/search?search=${{encodeURIComponent(query)}}`);
            const posts = await res.json();
            
            let html = '';
            posts.forEach(p => {{
                html += `<div class=""col-md-4 mb-4"">
                    <div class=""card h-100"">
                        ${{p.imagePath ? `<img src=""${{p.imagePath}}"" class=""card-img-top"" alt=""${{p.title}}"">`  : ''}}
                        <div class=""card-body"">
                            <h5 class=""card-title"">${{p.title}}</h5>
                            <p class=""card-text"">${{p.content.substring(0, 100)}}...</p>
                            <div class=""mb-2"">
                                ${{p.categories.map(c => `<span class=""badge bg-secondary"">${{c}}</span> `).join('')}}
                            </div>
                        </div>
                        <div class=""card-footer"">
                            <small class=""text-muted"">${{new Date(p.createdAt).toLocaleDateString()}}</small>
                        </div>
                    </div>
                </div>`;
            }});
            document.getElementById('postsContainer').innerHTML = html || '<p>No posts found</p>';
        }}
    </script>
</body>
</html>";

    return Results.Content(html, "text/html");
}

IResult GetAboutPage()
{
    var html = @"
<!DOCTYPE html>
<html lang=""en"">
<head>
    <meta charset=""UTF-8"">
    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
    <title>About - MiniBlog</title>
    <link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet"">
    <link rel=""stylesheet"" href=""/css/style.css"">
</head>
<body>
    <nav class=""navbar navbar-expand-lg navbar-dark bg-dark"">
        <div class=""container"">
            <a class=""navbar-brand"" href=""/"">MiniBlog</a>
        </div>
    </nav>

    <div class=""container mt-5"">
        <h1>About MiniBlog</h1>
        <p class=""lead"">Welcome to MiniBlog, a modern blogging platform built with ASP.NET Core Minimal APIs.</p>

        <h2>Our Mission</h2>
        <p>MiniBlog is designed to provide a simple, yet powerful platform for sharing your thoughts and ideas with the world. 
        Whether you're interested in technology, lifestyle, travel, or any other topic, MiniBlog has a place for your voice.</p>

        <h2>Features</h2>
        <ul>
            <li>Create and manage blog posts with images</li>
            <li>Organize posts by categories</li>
            <li>Search through posts by keywords</li>
            <li>Simple and intuitive user interface</li>
            <li>Built with modern web technologies</li>
        </ul>

        <h2>Technologies Used</h2>
        <p>MiniBlog is built using:</p>
        <ul>
            <li>ASP.NET Core 8.0</li>
            <li>Entity Framework Core</li>
            <li>SQLite Database</li>
            <li>Bootstrap 5</li>
            <li>HTML5 & JavaScript</li>
        </ul>

        <a href=""/"" class=""btn btn-primary mt-4"">Back to Home</a>
    </div>

    <footer class=""bg-dark text-white mt-5 py-4"">
        <div class=""container text-center"">
            <p>&copy; 2024 MiniBlog. All rights reserved.</p>
        </div>
    </footer>

    <script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script>
</body>
</html>";

    return Results.Content(html, "text/html");
}

app.Run();
