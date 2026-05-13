using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

public class ChatController : Controller
{
    [HttpPost]
    public async Task<IActionResult> SendMessage(string question)
    {
        if (string.IsNullOrEmpty(question))
            return Json(new { reply = "Vui lòng nhập câu hỏi." });

        using (var client = new HttpClient())
        {
            client.BaseAddress = new Uri("http://localhost:8000"); // Backend API
            var payload = new { text = question };
            var json = JsonConvert.SerializeObject(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("/api/chat", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            dynamic result = JsonConvert.DeserializeObject(responseContent);
            string botReply = result?.answer ?? "Xin lỗi, tôi không hiểu.";

            return Json(new { reply = botReply });
        }
    }
}
