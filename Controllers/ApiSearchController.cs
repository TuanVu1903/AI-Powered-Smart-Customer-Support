using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApp.Controllers;
using WebApp.Models;

public class ImageSearchController : BaseController
{
    private readonly HttpClient _httpClient;

    public ImageSearchController(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    [HttpPost("/search")]
    public async Task<IActionResult> SearchByImage(IFormFile imageFile)
    {
        // Kiểm tra file hình ảnh
        if (imageFile == null || imageFile.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        try
        {
            // URL của Flask server
            var flaskApiUrl = "http://localhost:5000/search";

            // Tạo nội dung multipart/form-data để gửi file
            using var content = new MultipartFormDataContent();
            using var fileStream = imageFile.OpenReadStream();
            var streamContent = new StreamContent(fileStream)
            {
                Headers = { ContentType = new MediaTypeHeaderValue("multipart/form-data") }
            };
            content.Add(streamContent, "file", imageFile.FileName);

            // Gửi yêu cầu POST tới Flask server
            var response = await _httpClient.PostAsync(flaskApiUrl, content);

            // Kiểm tra phản hồi từ Flask server
            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode, "Error calling Flask API.");
            }

            // Đọc kết quả trả về từ Flask server
            var resultJson = await response.Content.ReadAsStringAsync();

            // Chỉ deserialize phần ID từ JSON
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true // Ignore case của tên thuộc tính
            };

            var results = JsonSerializer.Deserialize<List<Product>>(resultJson, options);

            // Kiểm tra kết quả
            if (results == null || results.Count == 0)
            {
                return View("Results", new List<Product>()); // Hiển thị kết quả rỗng nếu không có dữ liệu
            }
            List<HangHoa> LHH = new List<HangHoa>();
            foreach (var result in results){
                long idToSearch = result.id;
                HangHoa HH = Provider.HangHoa.GetByIdK(idToSearch);
                LHH.Add(HH);
            }
            ViewBag.lhh = LHH;
            // Truyền danh sách kết quả vào View
            return View("Results");
        }
        catch (Exception ex)
        {
            // Trả về lỗi nếu xảy ra exception
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    public class Product
{
    public int id { get; set; }
}

}
