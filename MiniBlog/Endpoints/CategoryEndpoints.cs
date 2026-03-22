using Microsoft.EntityFrameworkCore;
using MiniBlog.Data;
using MiniBlog.Models;

namespace MiniBlog.Endpoints;

public static class CategoryEndpoints
{
    public static void MapCategoryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/categories")
            .WithTags("Categories");

        group.MapGet("/", GetAllCategories)
            .WithName("GetCategories")
            .WithOpenApi();

        group.MapGet("/add", GetAddCategoryForm)
            .WithName("GetAddCategoryForm")
            .WithOpenApi();

        group.MapPost("/add", AddCategory)
            .WithName("AddCategory")
            .WithOpenApi();

        group.MapGet("/edit/{id}", GetEditCategoryForm)
            .WithName("GetEditCategoryForm")
            .WithOpenApi();

        group.MapPost("/edit/{id}", EditCategory)
            .WithName("EditCategory")
            .WithOpenApi();

        group.MapGet("/delete", GetDeleteCategoryList)
            .WithName("GetDeleteCategoryList")
            .WithOpenApi();

        group.MapPost("/delete/{id}", DeleteCategory)
            .WithName("DeleteCategory")
            .WithOpenApi();
    }

    private static async Task<IResult> GetAllCategories(BlogContext db)
    {
        var categories = await db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Description,
                Link = $"/posts/category/{c.Name.ToLower()}"
            })
            .ToListAsync();

        return Results.Ok(categories);
    }

    private static IResult GetAddCategoryForm()
    {
        return Results.Content(GetAddCategoryHtml(), "text/html");
    }

    private static async Task<IResult> AddCategory(BlogContext db, IFormCollection form)
    {
        var name = form["name"].ToString();
        var description = form["description"].ToString();

        if (string.IsNullOrWhiteSpace(name))
            return Results.BadRequest(new { error = "Category name is required" });

        if (await db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
            return Results.BadRequest(new { error = "Category already exists" });

        var category = new Category
        {
            Name = name,
            Description = description,
            CreatedAt = DateTime.UtcNow
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return Results.Created($"/categories/{category.Id}", new { message = "Category created successfully", categoryId = category.Id });
    }

    private static async Task<IResult> GetEditCategoryForm(BlogContext db, int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null)
            return Results.NotFound(new { message = "Category not found" });

        return Results.Content(GetEditCategoryHtml(category), "text/html");
    }

    private static async Task<IResult> EditCategory(BlogContext db, int id, IFormCollection form)
    {
        var category = await db.Categories.FindAsync(id);
        if (category == null)
            return Results.NotFound(new { message = "Category not found" });

        category.Name = form["name"].ToString();
        category.Description = form["description"].ToString();

        db.Categories.Update(category);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Category updated successfully" });
    }

    private static async Task<IResult> GetDeleteCategoryList(BlogContext db)
    {
        var categories = await db.Categories.OrderBy(c => c.Name).ToListAsync();
        return Results.Content(GetDeleteCategoryListHtml(categories), "text/html");
    }

    private static async Task<IResult> DeleteCategory(BlogContext db, int id)
    {
        var category = await db.Categories.Include(c => c.Posts).FirstOrDefaultAsync(c => c.Id == id);
        if (category == null)
            return Results.NotFound(new { message = "Category not found" });

        if (category.Posts.Any())
            return Results.BadRequest(new { error = "Cannot delete category with posts" });

        db.Categories.Remove(category);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Category deleted successfully" });
    }

    private static string GetAddCategoryHtml() =>
        @"<!DOCTYPE html><html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Add Category</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Add New Category</h1><form id=""addCategoryForm"" method=""POST""><div class=""mb-3""><label for=""name"" class=""form-label"">Category Name</label><input type=""text"" class=""form-control"" id=""name"" name=""name"" required></div><div class=""mb-3""><label for=""description"" class=""form-label"">Description</label><textarea class=""form-control"" id=""description"" name=""description"" rows=""3""></textarea></div><button type=""submit"" class=""btn btn-primary"">Add Category</button><a href=""/categories"" class=""btn btn-secondary"">Cancel</a></form></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>document.getElementById('addCategoryForm').addEventListener('submit', async (e) => {e.preventDefault();const formData = new FormData(this);const res = await fetch('/categories/add', { method: 'POST', body: formData });if (res.ok) {alert('Category added successfully!');window.location.href = '/categories';} else {const error = await res.json();alert('Error: ' + error.error);}});
</script></body></html>";

    private static string GetEditCategoryHtml(Category category) =>
        $@"<!DOCTYPE html><html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Edit Category</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Edit Category</h1><form id=""editCategoryForm"" method=""POST""><div class=""mb-3""><label for=""name"" class=""form-label"">Category Name</label><input type=""text"" class=""form-control"" id=""name"" name=""name"" value=""{category.Name}"" required></div><div class=""mb-3""><label for=""description"" class=""form-label"">Description</label><textarea class=""form-control"" id=""description"" name=""description"" rows=""3"">{category.Description}</textarea></div><button type=""submit"" class=""btn btn-primary"">Update Category</button><a href=""/categories"" class=""btn btn-secondary"">Cancel</a></form></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>document.getElementById('editCategoryForm').addEventListener('submit', async (e) => {{e.preventDefault();const formData = new FormData(this);const res = await fetch('/categories/edit/{category.Id}', {{ method: 'POST', body: formData }});if (res.ok) {{alert('Category updated successfully!');window.location.href = '/categories';}} else {{const error = await res.json();alert('Error: ' + error.error);}}}}));
</script></body></html>";

    private static string GetDeleteCategoryListHtml(List<Category> categories)
    {
        var categoriesHtml = string.Join("", categories.Select(c =>
            $@"<tr><td>{c.Name}</td><td>{c.Description}</td><td><button class=""btn btn-sm btn-danger"" onclick=""deleteCategory({c.Id})"">Delete</button></td></tr>"
        ));

        return $@"<!DOCTYPE html><html lang=""en""><head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Delete Categories</title><link href=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css"" rel=""stylesheet""><link rel=""stylesheet"" href=""/css/style.css""></head><body><nav class=""navbar navbar-expand-lg navbar-dark bg-dark""><div class=""container""><a class=""navbar-brand"" href=""/"">MiniBlog</a></div></nav><div class=""container mt-5""><h1>Delete Categories</h1><table class=""table table-striped""><thead><tr><th>Name</th><th>Description</th><th>Action</th></tr></thead><tbody>{categoriesHtml}</tbody></table><a href=""/categories"" class=""btn btn-secondary"">Back</a></div><script src=""https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/js/bootstrap.bundle.min.js""></script><script>async function deleteCategory(id) {{if (confirm('Are you sure?')) {{const res = await fetch(`/categories/delete/${{id}}`, {{ method: 'POST' }});if (res.ok) {{alert('Category deleted!');window.location.reload();}} else {{const error = await res.json();alert('Error: ' + error.error);}}}}}}
</script></body></html>";
    }
}
