//using Microsoft.AspNetCore.Mvc;
//using Npgsql;
//using WebApplication3.Models;

//[ApiController]
//[Route("api/[controller]")]
//public class CountryController : ControllerBase
//{
//  private readonly string _connectionString;

//  public CountryController(IConfiguration configuration)
//  {
//    _connectionString = configuration.GetConnectionString("DefaultConnection");
//  }

//  // ✅ GET ALL (Sorted + Clean)
//  [HttpGet]
//  public IActionResult GetAll()
//  {
//    var list = new List<Country>();

//    using var con = new NpgsqlConnection(_connectionString);
//    con.Open();

//    var cmd = new NpgsqlCommand(
//        "SELECT \"Id\",\"Name\",\"SortOrder\" FROM \"Countries\" ORDER BY \"SortOrder\"", con);

//    using var reader = cmd.ExecuteReader();

//    while (reader.Read())
//    {
//      list.Add(new Country
//      {
//        Id = reader.GetGuid(0),
//        Name = reader.GetString(1),
//        SortOrder = reader.GetInt32(2)
//      });
//    }

//    return Ok(list);
//  }

//  // ✅ CREATE
//  [HttpPost]
//  public IActionResult Create(Country country)
//  {
//    using var con = new NpgsqlConnection(_connectionString);
//    con.Open();

//    var id = Guid.NewGuid();

//    var cmd = new NpgsqlCommand(
//        "INSERT INTO \"Countries\" (\"Id\",\"Name\",\"SortOrder\") VALUES (@id,@name,@order)", con);

//    cmd.Parameters.AddWithValue("@id", id);
//    cmd.Parameters.AddWithValue("@name", country.Name);
//    cmd.Parameters.AddWithValue("@order", country.SortOrder);

//    cmd.ExecuteNonQuery();

//    return Ok(new { message = "Country Added", id });
//  }

//  // ✅ UPDATE (NEW)
//  [HttpPut("{id}")]
//  public IActionResult Update(Guid id, Country country)
//  {
//    using var con = new NpgsqlConnection(_connectionString);
//    con.Open();

//    var cmd = new NpgsqlCommand(
//        "UPDATE \"Countries\" SET \"Name\"=@name, \"SortOrder\"=@order WHERE \"Id\"=@id", con);

//    cmd.Parameters.AddWithValue("@id", id);
//    cmd.Parameters.AddWithValue("@name", country.Name);
//    cmd.Parameters.AddWithValue("@order", country.SortOrder);

//    int rows = cmd.ExecuteNonQuery();

//    if (rows == 0)
//      return NotFound("Country not found");

//    return Ok(new { message = "Updated Successfully", id });
//  }

//  // ✅ DELETE (SAFE - FK CHECK)
//  [HttpDelete("{id}")]
//  public IActionResult Delete(Guid id)
//  {
//    using var con = new NpgsqlConnection(_connectionString);
//    con.Open();

//    // 🔥 Check if country is used in Students
//    var checkCmd = new NpgsqlCommand(
//        "SELECT COUNT(*) FROM \"Students\" WHERE \"CountryId\"=@id", con);

//    checkCmd.Parameters.AddWithValue("@id", id);

//    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

//    if (count > 0)
//    {
//      return BadRequest(new { message = "Cannot delete. Country is used by students.", id });
//    }

//    // 🔥 Delete if safe
//    var cmd = new NpgsqlCommand(
//        "DELETE FROM \"Countries\" WHERE \"Id\"=@id", con);

//    cmd.Parameters.AddWithValue("@id", id);

//    int rows = cmd.ExecuteNonQuery();

//    if (rows == 0)
//      return NotFound("Country not found");

//    return Ok(new { message = "Deleted Successfully", id });
//  }
//}


using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Text.Json;
using WebApplication3.Data;
using WebApplication3.Models;

[ApiController]
[Route("api/[controller]")]
public class CountryController : ControllerBase
{
  private readonly AppDbContext _context;

  public CountryController(AppDbContext context)
  {
    _context = context;
  }

  // ✅ GET ALL (Sorted)
  [HttpGet]
  public async Task<IActionResult> GetAll()
  {
    var list = await _context.Countries
        .OrderBy(c => c.SortOrder)
        .ToListAsync();

    return Ok(list);
  }

  // ✅ CREATE
  [HttpPost]
  public async Task<IActionResult> Create(Country country)
  {
    country.Id = Guid.NewGuid();

    _context.Countries.Add(country);
    await _context.SaveChangesAsync();

    return Ok(new { message = "Country Added", id = country.Id });
  }

  // ✅ UPDATE
  //[HttpPut("{id}")]
  //public async Task<IActionResult> Update(Guid id, Country country)
  //{
  //  var existing = await _context.Countries.FindAsync(id);

  //  if (existing == null)
  //    return NotFound("Country not found");

  //  existing.Name = country.Name;
  //  existing.SortOrder = country.SortOrder;

  //  await _context.SaveChangesAsync();

  //  return Ok(new { message = "Updated Successfully", id });
  //}

  [HttpPatch("{id}")]
  public async Task<IActionResult> Patch(Guid id, [FromBody] JsonElement data)
  {
    var country = await _context.Countries.FindAsync(id);

    if (country == null)
      return NotFound("Country not found");

    // 🔥 update only provided fields
    if (data.TryGetProperty("name", out var name))
      country.Name = name.GetString();

    if (data.TryGetProperty("sortOrder", out var sortOrder))
      country.SortOrder = sortOrder.GetInt32();

    await _context.SaveChangesAsync();

    return Ok(new { message = "Patched Successfully", id });
  }

  // ✅ DELETE (WITH FK CHECK)
  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(Guid id)
  {
    var country = await _context.Countries.FindAsync(id);

    if (country == null)
      return NotFound("Country not found");

    // 🔥 FK CHECK
    bool isUsed = await _context.Students
        .AnyAsync(s => s.CountryId == id);

    if (isUsed)
    {
      return BadRequest(new
      {
        message = "Cannot delete. Country is used by students.",
        id
      });
    }

    _context.Countries.Remove(country);
    await _context.SaveChangesAsync();

    return Ok(new { message = "Deleted Successfully", id });
  }
}

// ✅ PATCH (Partial Update)
//[HttpPatch("{id}")]
//public IActionResult Patch(Guid id, [FromBody] Country country)
//{
//  using var con = new NpgsqlConnection(_connectionString);
//  con.Open();

//  // 🔥 Build dynamic update query (only update provided fields)
//  var updates = new List<string>();
//  var cmd = new NpgsqlCommand();
//  cmd.Connection = con;

//  if (!string.IsNullOrEmpty(country.Name))
//  {
//    updates.Add("\"Name\"=@name");
//    cmd.Parameters.AddWithValue("@name", country.Name);
//  }

//  if (country.SortOrder != 0)
//  {
//    updates.Add("\"SortOrder\"=@order");
//    cmd.Parameters.AddWithValue("@order", country.SortOrder);
//  }

//  if (updates.Count == 0)
//    return BadRequest("No fields to update");

//  cmd.CommandText = $"UPDATE \"Countries\" SET {string.Join(",", updates)} WHERE \"Id\"=@id";
//  cmd.Parameters.AddWithValue("@id", id);

//  int rows = cmd.ExecuteNonQuery();

//  if (rows == 0)
//    return NotFound("Country not found");

//  return Ok(new { message = "Updated Successfully", id });
//}


