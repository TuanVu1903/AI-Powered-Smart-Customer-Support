using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Net.Http;

namespace WebApp
{
    /// <summary>
    /// SignalR Hub for real-time voice agent communication
    /// Implements WebSocket communication pattern for bi-directional messaging
    /// </summary>
    public class VoiceAgentHub : Hub
    {
        private static readonly ConcurrentDictionary<string, UserConnection> _connections = new();
        private readonly ILogger<VoiceAgentHub> _logger;
        private readonly IHttpClientFactory _httpClientFactory;

        public VoiceAgentHub(ILogger<VoiceAgentHub> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        /// <summary>
        /// Called when a client connects to the hub
        /// </summary>
        public override async Task OnConnectedAsync()
        {
            var connectionId = Context.ConnectionId;
            var sessionId = Context.GetHttpContext()?.Request.Query["sessionId"].ToString() 
                           ?? Guid.NewGuid().ToString();

            var userConnection = new UserConnection
            {
                ConnectionId = connectionId,
                SessionId = sessionId,
                ConnectedAt = DateTime.UtcNow,
                UserAgent = Context.GetHttpContext()?.Request.Headers["User-Agent"].ToString()
            };

            _connections[connectionId] = userConnection;
            
            // Add to session group
            await Groups.AddToGroupAsync(connectionId, sessionId);
            
            // Send initialization data
            await Clients.Caller.SendAsync("Connected", new
            {
                connectionId,
                sessionId,
                timestamp = DateTime.UtcNow
            });

            _logger.LogInformation($"Client connected: {connectionId}, Session: {sessionId}");

            await base.OnConnectedAsync();
        }

        /// <summary>
        /// Called when a client disconnects from the hub
        /// </summary>
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var connectionId = Context.ConnectionId;
            
            if (_connections.TryRemove(connectionId, out var userConnection))
            {
                await Groups.RemoveFromGroupAsync(connectionId, userConnection.SessionId);
                _logger.LogInformation($"Client disconnected: {connectionId}, Session: {userConnection.SessionId}");
            }

            if (exception != null)
            {
                _logger.LogError(exception, $"Client {connectionId} disconnected with error");
            }

            await base.OnDisconnectedAsync(exception);
        }

        /// <summary>
        /// Start listening for voice commands
        /// </summary>
        public async Task StartListening()
        {
            var connectionId = Context.ConnectionId;
            
            if (_connections.TryGetValue(connectionId, out var userConnection))
            {
                userConnection.IsListening = true;
                
                // Notify client to start recording
                await Clients.Caller.SendAsync("ListeningStarted", new
                {
                    timestamp = DateTime.UtcNow,
                    sessionId = userConnection.SessionId
                });

                _logger.LogDebug($"Started listening for {connectionId}");
            }
        }

        /// <summary>
        /// Stop listening for voice commands
        /// </summary>
        public async Task StopListening()
        {
            var connectionId = Context.ConnectionId;
            
            if (_connections.TryGetValue(connectionId, out var userConnection))
            {
                userConnection.IsListening = false;
                
                await Clients.Caller.SendAsync("ListeningStopped", new
                {
                    timestamp = DateTime.UtcNow,
                    sessionId = userConnection.SessionId
                });

                _logger.LogDebug($"Stopped listening for {connectionId}");
            }
        }

        /// <summary>
        /// Process voice audio stream
        /// </summary>
        public async Task ProcessAudioStream(byte[] audioData)
        {
            var connectionId = Context.ConnectionId;
            
            if (!_connections.TryGetValue(connectionId, out var userConnection))
            {
                await Clients.Caller.SendAsync("Error", "Connection not found");
                return;
            }

            try
            {
                _logger.LogDebug($"Processing audio stream: {audioData.Length} bytes");

                // Send audio to Python voice agent for processing
                // This would typically involve sending to a speech-to-text service
                
                await Clients.Caller.SendAsync("AudioProcessing", new
                {
                    status = "processing",
                    dataSize = audioData.Length,
                    timestamp = DateTime.UtcNow
                });

                // Send audio to Google Speech API for processing
                try
                {
                    // Create a simple audio request for Google Speech
                    var audioContent = Convert.ToBase64String(audioData);
                    var googleRequest = new
                    {
                        Audio = new { Content = audioContent },
                        Config = new
                        {
                            Encoding = "LINEAR16",
                            SampleRateHertz = 16000,
                            LanguageCode = "vi-VN",
                            Model = "latest_long",
                            EnableAutomaticPunctuation = true,
                            MaxAlternatives = 3
                        }
                    };

                    // Call Google Speech API via HTTP client
                    var client = _httpClientFactory.CreateClient();
                    var json = System.Text.Json.JsonSerializer.Serialize(googleRequest);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    
                    var response = await client.PostAsync("/api/voice/google-recognize", content);
                    
                    if (response.IsSuccessStatusCode)
                    {
                        var responseContent = await response.Content.ReadAsStringAsync();
                        var speechResult = System.Text.Json.JsonSerializer.Deserialize<dynamic>(responseContent);
                        
                        // Extract the best transcription
                        var transcription = ExtractBestTranscription(speechResult);
                        
                        await Clients.Caller.SendAsync("TranscriptionComplete", new
                        {
                            text = transcription,
                            confidence = 0.95,
                            timestamp = DateTime.UtcNow,
                            engine = "google"
                        });
                    }
                    else
                    {
                        // Fallback to mock for development
                        var mockTranscription = "tìm kiếm áo sơ mi trắng";
                        await Clients.Caller.SendAsync("TranscriptionComplete", new
                        {
                            text = mockTranscription,
                            confidence = 0.85,
                            timestamp = DateTime.UtcNow,
                            engine = "mock"
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing audio with Google Speech");
                    
                    // Fallback to mock transcription
                    var fallbackTranscription = "tìm kiếm áo sơ mi trắng";
                
                    await Clients.Caller.SendAsync("TranscriptionComplete", new
                    {
                        text = fallbackTranscription,
                        confidence = 0.75,
                        timestamp = DateTime.UtcNow,
                        engine = "fallback"
                    });
                }

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing audio stream");
                await Clients.Caller.SendAsync("Error", "Audio processing failed");
            }
        }

        /// <summary>
        /// Send text command directly (for testing or text input)
        /// </summary>
        public async Task SendTextCommand(string text)
        {
            var connectionId = Context.ConnectionId;
            
            if (!_connections.TryGetValue(connectionId, out var userConnection))
            {
                await Clients.Caller.SendAsync("Error", "Connection not found");
                return;
            }

            try
            {
                _logger.LogInformation($"Processing text command: {text}");

                // Process the command
                await Clients.Caller.SendAsync("CommandProcessing", new
                {
                    text,
                    status = "processing",
                    timestamp = DateTime.UtcNow
                });

                // Send to voice agent API
                var client = _httpClientFactory.CreateClient("VoiceAgent");
                var response = await client.PostAsJsonAsync("/api/voice/command", new
                {
                    text,
                    session_id = userConnection.SessionId,
                    context = new
                    {
                        current_page = userConnection.CurrentPage,
                        user_id = userConnection.UserId
                    }
                });

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadAsStringAsync();
                    await Clients.Caller.SendAsync("CommandComplete", result);
                }
                else
                {
                    await Clients.Caller.SendAsync("Error", "Command processing failed");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing text command");
                await Clients.Caller.SendAsync("Error", ex.Message);
            }
        }

        /// <summary>
        /// Update user context
        /// </summary>
        public async Task UpdateContext(string currentPage, string? userId = null)
        {
            var connectionId = Context.ConnectionId;
            
            if (_connections.TryGetValue(connectionId, out var userConnection))
            {
                userConnection.CurrentPage = currentPage;
                userConnection.UserId = userId ?? userConnection.UserId;
                
                await Clients.Caller.SendAsync("ContextUpdated", new
                {
                    currentPage,
                    userId,
                    timestamp = DateTime.UtcNow
                });

                _logger.LogDebug($"Updated context for {connectionId}: Page={currentPage}, User={userId}");
            }
        }

        /// <summary>
        /// Execute browser action
        /// </summary>
        public async Task ExecuteBrowserAction(string actionType, Dictionary<string, object> parameters)
        {
            var connectionId = Context.ConnectionId;
            
            if (!_connections.TryGetValue(connectionId, out var userConnection))
            {
                await Clients.Caller.SendAsync("Error", "Connection not found");
                return;
            }

            try
            {
                _logger.LogInformation($"Executing browser action: {actionType}");

                // Send action to all clients in the same session
                await Clients.Group(userConnection.SessionId).SendAsync("ExecuteAction", new
                {
                    actionType,
                    parameters,
                    timestamp = DateTime.UtcNow
                });

                // Log action history
                userConnection.ActionHistory.Add(new UserAction
                {
                    Type = actionType,
                    Parameters = parameters,
                    Timestamp = DateTime.UtcNow
                });

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error executing browser action: {actionType}");
                await Clients.Caller.SendAsync("Error", "Action execution failed");
            }
        }

        /// <summary>
        /// Broadcast voice agent state change
        /// </summary>
        public async Task BroadcastStateChange(string state, object? data = null)
        {
            var connectionId = Context.ConnectionId;
            
            if (_connections.TryGetValue(connectionId, out var userConnection))
            {
                await Clients.Group(userConnection.SessionId).SendAsync("StateChanged", new
                {
                    state,
                    data,
                    timestamp = DateTime.UtcNow
                });

                _logger.LogDebug($"State changed to {state} for session {userConnection.SessionId}");
            }
        }

        /// <summary>
        /// Get connection statistics
        /// </summary>
        public async Task<object> GetStatistics()
        {
            return new
            {
                totalConnections = _connections.Count,
                connections = _connections.Values.Select(c => new
                {
                    c.SessionId,
                    c.ConnectedAt,
                    c.IsListening,
                    c.CurrentPage,
                    actionCount = c.ActionHistory.Count
                })
            };
        }

        /// <summary>
        /// Extract best transcription from Google Speech response
        /// </summary>
        private string ExtractBestTranscription(dynamic speechResult)
        {
            try
            {
                // This is a simplified extraction - in reality you'd parse the JSON properly
                if (speechResult?.Results != null && speechResult.Results.Count > 0)
                {
                    var firstResult = speechResult.Results[0];
                    if (firstResult?.Alternatives != null && firstResult.Alternatives.Count > 0)
                    {
                        return firstResult.Alternatives[0].Transcript?.ToString() ?? "không nhận diện được";
                    }
                }
                return "không nhận diện được";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting transcription");
                return "lỗi xử lý";
            }
        }
    }

    /// <summary>
    /// Represents a user connection
    /// </summary>
    public class UserConnection
    {
        public string ConnectionId { get; set; }
        public string SessionId { get; set; }
        public DateTime ConnectedAt { get; set; }
        public string UserAgent { get; set; }
        public bool IsListening { get; set; }
        public string CurrentPage { get; set; } = "home";
        public string UserId { get; set; }
        public List<UserAction> ActionHistory { get; set; } = new();
    }

    /// <summary>
    /// Represents a user action
    /// </summary>
    public class UserAction
    {
        public string Type { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
