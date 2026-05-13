using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Net.WebSockets;
using System.Threading;
using Google.Cloud.Speech.V1;
using Google.Apis.Auth.OAuth2;
using System.IO;
using System.Linq;
using static Google.Cloud.Speech.V1.RecognitionConfig.Types;

namespace WebApp.Controllers
{
    /// <summary>
    /// Google Speech-to-Text API Controller
    /// Provides high-accuracy Vietnamese speech recognition like YouTube
    /// </summary>
    [ApiController]
    [Route("api/voice")]
    public class GoogleSpeechController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<GoogleSpeechController> _logger;

        public GoogleSpeechController(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<GoogleSpeechController> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>
        /// Get Google Speech configuration (secure endpoint)
        /// </summary>
        [HttpGet("google-config")]
        public IActionResult GetGoogleConfig()
        {
            try
            {
                var projectId = _configuration["GoogleSpeech:ProjectId"];
                var enabled = _configuration.GetValue<bool>("GoogleSpeech:Enabled");
                var model = _configuration["GoogleSpeech:Model"];
                var language = _configuration["GoogleSpeech:Language"];
                
                if (string.IsNullOrEmpty(projectId))
                {
                    _logger.LogWarning("Google Speech not configured");
                    return BadRequest(new { error = "Google Speech not configured" });
                }

                // Return configuration for client-side use
                return Ok(new { 
                    projectId = projectId,
                    enabled = enabled,
                    model = model,
                    language = language,
                    hasCredentials = !string.IsNullOrEmpty(_configuration["GoogleSpeech:ServiceAccountKeyPath"])
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving Google config");
                return StatusCode(500, new { error = "Internal server error" });
            }
        }

        /// <summary>
        /// Process audio file with Google Speech-to-Text API
        /// </summary>
        [HttpPost("google-recognize")]
        public async Task<IActionResult> RecognizeAudio([FromBody] GoogleSpeechRequest request)
        {
            try
            {
                var keyPath = _configuration["GoogleSpeech:ServiceAccountKeyPath"];
                var enabled = _configuration.GetValue<bool>("GoogleSpeech:Enabled");
                
                if (!enabled || string.IsNullOrEmpty(keyPath))
                {
                    _logger.LogWarning("Google Speech API not configured or disabled");
                    return BadRequest(new { error = "Google Speech API not configured" });
                }

                _logger.LogInformation("Processing audio with Google Speech-to-Text API using Service Account");

                // Initialize Google Speech client with Service Account
                var credential = GoogleCredential.FromFile(keyPath);
                var speechClient = new SpeechClientBuilder
                {
                    CredentialsPath = keyPath
                }.Build();

                // Get configuration from appsettings
                var speechContextPhrases = _configuration.GetSection("GoogleSpeech:SpeechContexts").Get<string[]>() ?? new string[0];

                // Create recognition config
                var config = new Google.Cloud.Speech.V1.RecognitionConfig
                {
                    Encoding = GetAudioEncoding(request.Config.Encoding),
                    SampleRateHertz = request.Config.SampleRateHertz,
                    LanguageCode = request.Config.LanguageCode ?? _configuration["GoogleSpeech:Language"] ?? "vi-VN",
                    EnableAutomaticPunctuation = request.Config.EnableAutomaticPunctuation,
                    EnableWordTimeOffsets = request.Config.EnableWordTimeOffsets,
                    Model = request.Config.Model ?? _configuration["GoogleSpeech:Model"] ?? "latest_long",
                    UseEnhanced = request.Config.UseEnhanced,
                    MaxAlternatives = request.Config.MaxAlternatives > 0 ? request.Config.MaxAlternatives : 5,
                    ProfanityFilter = request.Config.ProfanityFilter
                };

                // Add speech contexts for Vietnamese optimization  
                if (speechContextPhrases.Length > 0)
                {
                    config.SpeechContexts.Add(new SpeechContext
                    {
                        Phrases = { speechContextPhrases },
                        Boost = 10.0f
                    });
                }

                // Convert base64 audio to bytes
                var audioBytes = Convert.FromBase64String(request.Audio.Content);
                var audio = RecognitionAudio.FromBytes(audioBytes);

                // Perform speech recognition
                var recognizeRequest = new RecognizeRequest
                {
                    Config = config,
                    Audio = audio
                };
                var response = await speechClient.RecognizeAsync(recognizeRequest);

                _logger.LogInformation($"Google Speech API request successful. Found {response.Results.Count} results");

                // Convert to our response format and enhance
                var customResponse = new GoogleSpeechResponse
                {
                    Results = response.Results.Select(result => new RecognitionResult
                    {
                        Alternatives = result.Alternatives.Select(alt => new SpeechRecognitionAlternative
                        {
                            Transcript = alt.Transcript,
                            Confidence = alt.Confidence,
                            Words = alt.Words.Select(word => new WordInfo
                            {
                                StartTime = word.StartTime.ToString(),
                                EndTime = word.EndTime.ToString(),
                                Word = word.Word
                            }).ToArray()
                        }).ToArray()
                    }).ToArray()
                };

                var enhancedResult = EnhanceVietnameseResult(customResponse);
                
                return Ok(enhancedResult);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogError(ex, "Google Service Account key file not found");
                return BadRequest(new { error = "Google Service Account key file not found" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing audio with Google Speech API");
                return StatusCode(500, new { error = "Internal server error", details = ex.Message });
            }
        }

        /// <summary>
        /// Convert string encoding to Google Speech AudioEncoding
        /// </summary>
        private AudioEncoding GetAudioEncoding(string? encoding)
        {
            if (string.IsNullOrEmpty(encoding))
                return AudioEncoding.Linear16;
                
            return encoding.ToUpper() switch
            {
                "LINEAR16" => AudioEncoding.Linear16,
                "FLAC" => AudioEncoding.Flac,
                "MULAW" => AudioEncoding.Mulaw,
                "AMR" => AudioEncoding.Amr,
                "AMR_WB" => AudioEncoding.AmrWb,
                "OGG_OPUS" => AudioEncoding.OggOpus,
                "SPEEX_WITH_HEADER_BYTE" => AudioEncoding.SpeexWithHeaderByte,
                "WEBM_OPUS" => AudioEncoding.WebmOpus,
                _ => AudioEncoding.Linear16
            };
        }

        /// <summary>
        /// WebSocket endpoint for real-time streaming (like YouTube)
        /// </summary>
        [Route("google-stream")]
        public async Task HandleStreamingRecognition()
        {
            if (HttpContext.WebSockets.IsWebSocketRequest)
            {
                using var webSocket = await HttpContext.WebSockets.AcceptWebSocketAsync();
                await ProcessStreamingRecognition(webSocket);
            }
            else
            {
                HttpContext.Response.StatusCode = 400;
            }
        }

        /// <summary>
        /// Process real-time streaming recognition
        /// </summary>
        private async Task ProcessStreamingRecognition(WebSocket webSocket)
        {
            try
            {
                var buffer = new byte[1024 * 4];
                var configReceived = false;
                GoogleSpeechStreamConfig config = null;

                _logger.LogInformation("Started streaming recognition session");

                while (webSocket.State == WebSocketState.Open)
                {
                    var result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Text)
                    {
                        // Receive configuration
                        var configJson = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        config = JsonConvert.DeserializeObject<GoogleSpeechStreamConfig>(configJson);
                        configReceived = true;
                        
                        _logger.LogInformation("Received streaming configuration");
                    }
                    else if (result.MessageType == WebSocketMessageType.Binary && configReceived)
                    {
                        // Process audio chunk
                        var audioData = new byte[result.Count];
                        Array.Copy(buffer, audioData, result.Count);

                        // Here you would typically send to Google's streaming API
                        // For now, we'll simulate the response
                        var mockResult = CreateMockStreamingResult("tìm kiếm áo sơ mi", 0.95f, false);
                        
                        var responseJson = JsonConvert.SerializeObject(mockResult);
                        var responseBytes = Encoding.UTF8.GetBytes(responseJson);
                        
                        await webSocket.SendAsync(
                            new ArraySegment<byte>(responseBytes),
                            WebSocketMessageType.Text,
                            true,
                            CancellationToken.None);
                    }
                    else if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in streaming recognition");
                if (webSocket.State == WebSocketState.Open)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.InternalServerError, "Server error", CancellationToken.None);
                }
            }
        }

        /// <summary>
        /// Enhance Vietnamese recognition results
        /// </summary>
        private GoogleSpeechResponse EnhanceVietnameseResult(GoogleSpeechResponse result)
        {
            if (result?.Results == null) return result;

            foreach (var recognitionResult in result.Results)
            {
                if (recognitionResult.Alternatives != null)
                {
                    foreach (var alternative in recognitionResult.Alternatives)
                    {
                        // Apply Vietnamese-specific corrections
                        alternative.Transcript = ApplyVietnameseCorrections(alternative.Transcript);
                        
                        // Boost confidence for Vietnamese commands
                        if (ContainsVietnameseCommands(alternative.Transcript))
                        {
                            alternative.Confidence = Math.Min(1.0f, alternative.Confidence * 1.1f);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Apply Vietnamese-specific corrections
        /// </summary>
        private string ApplyVietnameseCorrections(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;

            // Common Vietnamese corrections (same as client-side but server-side validation)
            var corrections = new Dictionary<string, string>
            {
                { "tim kiem", "tìm kiếm" },
                { "gio hang", "giỏ hàng" },
                { "them vao", "thêm vào" },
                { "mua hang", "mua hàng" },
                { "trang chu", "trang chủ" },
                { "qua lai", "quay lại" },
                { "thanh toan", "thanh toán" },
                { "cuon len", "cuộn lên" },
                { "cuon xuong", "cuộn xuống" },
                
                // English to Vietnamese
                { "search", "tìm kiếm" },
                { "cart", "giỏ hàng" },
                { "home", "trang chủ" },
                { "back", "quay lại" },
                { "buy", "mua" },
                { "add", "thêm" }
            };

            foreach (var correction in corrections)
            {
                text = System.Text.RegularExpressions.Regex.Replace(
                    text, 
                    $@"\b{correction.Key}\b", 
                    correction.Value, 
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase
                );
            }

            return text.Trim();
        }

        /// <summary>
        /// Check if text contains Vietnamese commands
        /// </summary>
        private bool ContainsVietnameseCommands(string text)
        {
            var commands = new[] 
            {
                "tìm kiếm", "giỏ hàng", "thêm vào", "mua hàng", "thanh toán",
                "trang chủ", "quay lại", "cuộn", "áo", "quần", "giày"
            };

            return commands.Any(cmd => text.Contains(cmd, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Create mock streaming result for testing
        /// </summary>
        private object CreateMockStreamingResult(string transcript, float confidence, bool isFinal)
        {
            return new
            {
                results = new[]
                {
                    new
                    {
                        alternatives = new[]
                        {
                            new
                            {
                                transcript = transcript,
                                confidence = confidence
                            }
                        },
                        isFinal = isFinal
                    }
                }
            };
        }
    }

    // DTOs for Google Speech API
    public class GoogleSpeechRequest
    {
        public AudioContent Audio { get; set; } = new();
        public RecognitionConfig Config { get; set; } = new();
    }

    public class AudioContent
    {
        public string Content { get; set; } = "";
    }

    public class RecognitionConfig
    {
        public string Encoding { get; set; } = "";
        public int SampleRateHertz { get; set; }
        public string LanguageCode { get; set; } = "";
        public bool EnableAutomaticPunctuation { get; set; }
        public bool EnableWordTimeOffsets { get; set; }
        public string Model { get; set; } = "";
        public bool UseEnhanced { get; set; }
        public int MaxAlternatives { get; set; }
        public bool ProfanityFilter { get; set; }
    }

    public class GoogleSpeechResponse
    {
        public RecognitionResult[] Results { get; set; } = Array.Empty<RecognitionResult>();
    }

    public class RecognitionResult
    {
        public SpeechRecognitionAlternative[] Alternatives { get; set; } = Array.Empty<SpeechRecognitionAlternative>();
    }

    public class SpeechRecognitionAlternative
    {
        public string Transcript { get; set; } = "";
        public float Confidence { get; set; }
        public WordInfo[] Words { get; set; } = Array.Empty<WordInfo>();
    }

    public class WordInfo
    {
        public string StartTime { get; set; } = "";
        public string EndTime { get; set; } = "";
        public string Word { get; set; } = "";
    }

    public class GoogleSpeechStreamConfig
    {
        public RecognitionConfig Config { get; set; } = new();
        public bool InterimResults { get; set; }
    }
}
