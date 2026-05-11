"""
Advanced Voice AI Agent System
Implements voice recognition, synthesis, and intelligent action execution
Following SOLID principles and design patterns
"""

import asyncio
import json
import logging
import uuid
from typing import Dict, List, Optional, Any, Callable
from dataclasses import dataclass, field
from enum import Enum
from abc import ABC, abstractmethod
import speech_recognition as sr
import pyttsx3
from groq import Groq
import numpy as np
from collections import deque
import threading
import queue
import time
import re
from functools import wraps
import websockets
import aiohttp

# Configure logging
logging.basicConfig(level=logging.INFO)
logger = logging.getLogger(__name__)

# ==================== DOMAIN MODELS ====================

class ActionType(Enum):
    """Enumeration of possible agent actions"""
    NAVIGATE = "navigate"
    CLICK = "click"
    FILL_FORM = "fill_form"
    SEARCH = "search"
    ADD_TO_CART = "add_to_cart"
    CHECKOUT = "checkout"
    SCROLL = "scroll"
    READ_CONTENT = "read_content"
    FILTER = "filter"
    SORT = "sort"
    LOGIN = "login"
    LOGOUT = "logout"
    GET_INFO = "get_info"
    CONFIRM = "confirm"
    CANCEL = "cancel"

class AgentState(Enum):
    """Agent operational states"""
    IDLE = "idle"
    LISTENING = "listening"
    PROCESSING = "processing"
    SPEAKING = "speaking"
    EXECUTING = "executing"
    ERROR = "error"
    WAITING_CONFIRMATION = "waiting_confirmation"

@dataclass
class VoiceCommand:
    """Represents a parsed voice command"""
    id: str = field(default_factory=lambda: str(uuid.uuid4()))
    raw_text: str = ""
    intent: str = ""
    entities: Dict[str, Any] = field(default_factory=dict)
    confidence: float = 0.0
    timestamp: float = field(default_factory=time.time)
    
@dataclass
class ActionResult:
    """Result of an executed action"""
    success: bool
    action_type: ActionType
    data: Optional[Dict[str, Any]] = None
    error: Optional[str] = None
    duration: float = 0.0

@dataclass
class AgentContext:
    """Maintains agent conversation context"""
    session_id: str = field(default_factory=lambda: str(uuid.uuid4()))
    user_profile: Dict[str, Any] = field(default_factory=dict)
    conversation_history: List[Dict[str, str]] = field(default_factory=list)
    current_page: str = "home"
    cart_items: List[Dict[str, Any]] = field(default_factory=list)
    preferences: Dict[str, Any] = field(default_factory=dict)
    
# ==================== INTERFACES (ABSTRACT CLASSES) ====================

class IVoiceProcessor(ABC):
    """Interface for voice processing"""
    
    @abstractmethod
    async def recognize_speech(self) -> Optional[str]:
        pass
    
    @abstractmethod
    async def synthesize_speech(self, text: str) -> None:
        pass

class ILanguageModel(ABC):
    """Interface for language model interactions"""
    
    @abstractmethod
    async def process_command(self, text: str, context: AgentContext) -> VoiceCommand:
        pass
    
    @abstractmethod
    async def generate_response(self, command: VoiceCommand, result: ActionResult) -> str:
        pass

class IActionExecutor(ABC):
    """Interface for action execution"""
    
    @abstractmethod
    async def execute(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        pass

# ==================== CONCRETE IMPLEMENTATIONS ====================

class AdvancedVoiceProcessor(IVoiceProcessor):
    """Advanced voice processing with noise reduction and VAD"""
    
    def __init__(self):
        self.recognizer = sr.Recognizer()
        self.microphone = sr.Microphone()
        self.tts_engine = pyttsx3.init()
        self._configure_tts()
        
        # Advanced audio processing parameters
        self.recognizer.energy_threshold = 3000
        self.recognizer.dynamic_energy_threshold = True
        self.recognizer.pause_threshold = 0.8
        self.recognizer.non_speaking_duration = 0.5
        
    def _configure_tts(self):
        """Configure text-to-speech engine"""
        voices = self.tts_engine.getProperty('voices')
        # Try to use a female voice if available
        for voice in voices:
            if 'female' in voice.name.lower():
                self.tts_engine.setProperty('voice', voice.id)
                break
        
        self.tts_engine.setProperty('rate', 180)  # Speed
        self.tts_engine.setProperty('volume', 0.9)  # Volume
        
    async def recognize_speech(self, timeout: int = 5) -> Optional[str]:
        """Recognize speech with advanced error handling"""
        try:
            with self.microphone as source:
                # Ambient noise adjustment
                logger.info("Adjusting for ambient noise...")
                self.recognizer.adjust_for_ambient_noise(source, duration=0.5)
                
                logger.info("Listening...")
                audio = await asyncio.get_event_loop().run_in_executor(
                    None, 
                    self.recognizer.listen, 
                    source,
                    timeout,
                    3  # phrase_time_limit
                )
                
            # Try multiple recognition services for redundancy
            try:
                # Primary: Google Speech Recognition
                text = await asyncio.get_event_loop().run_in_executor(
                    None,
                    self.recognizer.recognize_google,
                    audio,
                    None,
                    "vi-VN"  # Vietnamese language support
                )
                logger.info(f"Recognized: {text}")
                return text
                
            except sr.UnknownValueError:
                logger.warning("Speech not understood")
                return None
            except sr.RequestError as e:
                logger.error(f"Speech recognition error: {e}")
                return None
                
        except sr.WaitTimeoutError:
            logger.warning("No speech detected within timeout")
            return None
        except Exception as e:
            logger.error(f"Unexpected error in speech recognition: {e}")
            return None
            
    async def synthesize_speech(self, text: str) -> None:
        """Synthesize speech with emotional expression"""
        try:
            # Clean text for better pronunciation
            text = self._preprocess_text(text)
            
            await asyncio.get_event_loop().run_in_executor(
                None,
                self._speak_text,
                text
            )
        except Exception as e:
            logger.error(f"TTS error: {e}")
            
    def _preprocess_text(self, text: str) -> str:
        """Preprocess text for better TTS output"""
        # Remove excessive punctuation
        text = re.sub(r'[.]{2,}', '.', text)
        # Add pauses for better rhythm
        text = text.replace(',', ', ')
        return text
        
    def _speak_text(self, text: str):
        """Internal method to speak text"""
        self.tts_engine.say(text)
        self.tts_engine.runAndWait()

class GroqLanguageModel(ILanguageModel):
    """Groq-powered language understanding and generation"""
    
    def __init__(self, api_key: str):
        self.client = Groq(api_key=api_key)
        self.model = "llama-3.3-70b-versatile"
        
    async def process_command(self, text: str, context: AgentContext) -> VoiceCommand:
        """Process voice command using Groq LLM"""
        
        system_prompt = """You are an advanced e-commerce voice assistant. 
        Analyze the user's command and extract:
        1. Intent (navigate, search, add_to_cart, checkout, etc.)
        2. Entities (product names, quantities, filters, etc.)
        3. Confidence level (0-1)
        
        Current context:
        - Page: {current_page}
        - Cart items: {cart_count}
        - Recent actions: {recent_actions}
        
        Respond in JSON format:
        {
            "intent": "action_type",
            "entities": {"key": "value"},
            "confidence": 0.95
        }
        """.format(
            current_page=context.current_page,
            cart_count=len(context.cart_items),
            recent_actions=context.conversation_history[-3:] if context.conversation_history else []
        )
        
        try:
            response = await asyncio.get_event_loop().run_in_executor(
                None,
                self._call_groq,
                system_prompt,
                text
            )
            
            # Parse JSON response
            result = json.loads(response)
            
            return VoiceCommand(
                raw_text=text,
                intent=result.get("intent", "unknown"),
                entities=result.get("entities", {}),
                confidence=result.get("confidence", 0.5)
            )
            
        except Exception as e:
            logger.error(f"Error processing command: {e}")
            return VoiceCommand(
                raw_text=text,
                intent="unknown",
                confidence=0.0
            )
    
    def _call_groq(self, system_prompt: str, user_text: str) -> str:
        """Call Groq API"""
        completion = self.client.chat.completions.create(
            model=self.model,
            messages=[
                {"role": "system", "content": system_prompt},
                {"role": "user", "content": user_text}
            ],
            temperature=0.3,
            max_tokens=500
        )
        return completion.choices[0].message.content
        
    async def generate_response(self, command: VoiceCommand, result: ActionResult) -> str:
        """Generate natural language response"""
        
        if result.success:
            response_prompt = f"""
            Generate a natural, friendly response for successful action:
            Action: {result.action_type.value}
            Data: {result.data}
            Keep it concise and helpful. Use Vietnamese if the command was in Vietnamese.
            """
        else:
            response_prompt = f"""
            Generate a helpful error response:
            Action attempted: {result.action_type.value}
            Error: {result.error}
            Suggest alternatives. Be empathetic.
            """
            
        response = await asyncio.get_event_loop().run_in_executor(
            None,
            self._call_groq,
            "You are a helpful voice assistant. Generate natural responses.",
            response_prompt
        )
        
        return response

class WebActionExecutor(IActionExecutor):
    """Executes actions on the web interface"""
    
    def __init__(self, websocket_url: str):
        self.websocket_url = websocket_url
        self.action_handlers = self._initialize_handlers()
        
    def _initialize_handlers(self) -> Dict[str, Callable]:
        """Initialize action handlers using Strategy pattern"""
        return {
            ActionType.NAVIGATE: self._handle_navigation,
            ActionType.SEARCH: self._handle_search,
            ActionType.ADD_TO_CART: self._handle_add_to_cart,
            ActionType.CHECKOUT: self._handle_checkout,
            ActionType.CLICK: self._handle_click,
            ActionType.FILL_FORM: self._handle_fill_form,
            ActionType.SCROLL: self._handle_scroll,
            ActionType.FILTER: self._handle_filter,
            ActionType.SORT: self._handle_sort,
            ActionType.LOGIN: self._handle_login,
            ActionType.GET_INFO: self._handle_get_info,
        }
        
    async def execute(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Execute web action based on command"""
        
        start_time = time.time()
        
        try:
            action_type = ActionType(command.intent)
            
            if action_type not in self.action_handlers:
                return ActionResult(
                    success=False,
                    action_type=action_type,
                    error="Unsupported action type"
                )
                
            handler = self.action_handlers[action_type]
            result = await handler(command, context)
            
            result.duration = time.time() - start_time
            return result
            
        except Exception as e:
            logger.error(f"Action execution error: {e}")
            return ActionResult(
                success=False,
                action_type=ActionType.NAVIGATE,
                error=str(e),
                duration=time.time() - start_time
            )
            
    async def _send_websocket_command(self, action: Dict[str, Any]) -> Dict[str, Any]:
        """Send command via WebSocket to browser"""
        async with websockets.connect(self.websocket_url) as websocket:
            await websocket.send(json.dumps(action))
            response = await websocket.recv()
            return json.loads(response)
            
    async def _handle_navigation(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle navigation actions"""
        target_page = command.entities.get("page", "home")
        
        action = {
            "type": "navigate",
            "target": target_page,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        if response.get("success"):
            context.current_page = target_page
            
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.NAVIGATE,
            data={"page": target_page}
        )
        
    async def _handle_search(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle product search"""
        search_query = command.entities.get("query", "")
        
        action = {
            "type": "search",
            "query": search_query,
            "filters": command.entities.get("filters", {}),
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.SEARCH,
            data=response.get("results", [])
        )
        
    async def _handle_add_to_cart(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle adding items to cart"""
        product_id = command.entities.get("product_id")
        quantity = command.entities.get("quantity", 1)
        
        action = {
            "type": "add_to_cart",
            "product_id": product_id,
            "quantity": quantity,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        if response.get("success"):
            context.cart_items.append({
                "product_id": product_id,
                "quantity": quantity
            })
            
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.ADD_TO_CART,
            data={"product_id": product_id, "quantity": quantity}
        )
        
    async def _handle_checkout(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle checkout process"""
        action = {
            "type": "checkout",
            "cart_items": context.cart_items,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.CHECKOUT,
            data=response.get("order_details", {})
        )
        
    async def _handle_click(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle click actions"""
        element = command.entities.get("element")
        
        action = {
            "type": "click",
            "element": element,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.CLICK,
            data={"element": element}
        )
        
    async def _handle_fill_form(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle form filling"""
        form_data = command.entities.get("form_data", {})
        
        action = {
            "type": "fill_form",
            "data": form_data,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.FILL_FORM,
            data=form_data
        )
        
    async def _handle_scroll(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle scroll actions"""
        direction = command.entities.get("direction", "down")
        amount = command.entities.get("amount", 300)
        
        action = {
            "type": "scroll",
            "direction": direction,
            "amount": amount,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.SCROLL,
            data={"direction": direction, "amount": amount}
        )
        
    async def _handle_filter(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle product filtering"""
        filters = command.entities.get("filters", {})
        
        action = {
            "type": "filter",
            "filters": filters,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.FILTER,
            data={"filters": filters}
        )
        
    async def _handle_sort(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle sorting"""
        sort_by = command.entities.get("sort_by", "relevance")
        order = command.entities.get("order", "desc")
        
        action = {
            "type": "sort",
            "sort_by": sort_by,
            "order": order,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.SORT,
            data={"sort_by": sort_by, "order": order}
        )
        
    async def _handle_login(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle login"""
        username = command.entities.get("username")
        
        action = {
            "type": "login",
            "username": username,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        if response.get("success"):
            context.user_profile = response.get("user_profile", {})
            
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.LOGIN,
            data={"username": username}
        )
        
    async def _handle_get_info(self, command: VoiceCommand, context: AgentContext) -> ActionResult:
        """Handle information retrieval"""
        info_type = command.entities.get("info_type", "product")
        target = command.entities.get("target")
        
        action = {
            "type": "get_info",
            "info_type": info_type,
            "target": target,
            "session_id": context.session_id
        }
        
        response = await self._send_websocket_command(action)
        
        return ActionResult(
            success=response.get("success", False),
            action_type=ActionType.GET_INFO,
            data=response.get("info", {})
        )

# ==================== MAIN AGENT ORCHESTRATOR ====================

class VoiceAgent:
    """Main Voice Agent orchestrator using Observer and Mediator patterns"""
    
    def __init__(self, groq_api_key: str, websocket_url: str = "ws://localhost:8001/ws"):
        self.voice_processor = AdvancedVoiceProcessor()
        self.language_model = GroqLanguageModel(groq_api_key)
        self.action_executor = WebActionExecutor(websocket_url)
        self.context = AgentContext()
        self.state = AgentState.IDLE
        self.observers: List[Callable] = []
        self._running = False
        self._command_queue = asyncio.Queue()
        
    def attach_observer(self, observer: Callable):
        """Attach state change observer"""
        self.observers.append(observer)
        
    def _notify_observers(self, event: Dict[str, Any]):
        """Notify all observers of state changes"""
        for observer in self.observers:
            try:
                observer(event)
            except Exception as e:
                logger.error(f"Observer error: {e}")
                
    async def _set_state(self, new_state: AgentState):
        """Update agent state and notify observers"""
        old_state = self.state
        self.state = new_state
        
        self._notify_observers({
            "type": "state_change",
            "old_state": old_state.value,
            "new_state": new_state.value,
            "timestamp": time.time()
        })
        
    async def start(self):
        """Start the voice agent"""
        self._running = True
        
        # Start background tasks
        tasks = [
            asyncio.create_task(self._listen_loop()),
            asyncio.create_task(self._process_loop()),
            asyncio.create_task(self._heartbeat_loop())
        ]
        
        await self._set_state(AgentState.IDLE)
        logger.info("Voice Agent started successfully")
        
        try:
            await asyncio.gather(*tasks)
        except asyncio.CancelledError:
            logger.info("Voice Agent stopping...")
        finally:
            self._running = False
            
    async def stop(self):
        """Stop the voice agent"""
        self._running = False
        await self._set_state(AgentState.IDLE)
        logger.info("Voice Agent stopped")
        
    async def _listen_loop(self):
        """Continuous listening loop"""
        while self._running:
            try:
                if self.state == AgentState.IDLE:
                    await self._set_state(AgentState.LISTENING)
                    
                    # Listen for voice input
                    text = await self.voice_processor.recognize_speech()
                    
                    if text:
                        # Add to command queue
                        await self._command_queue.put(text)
                        self._notify_observers({
                            "type": "voice_input",
                            "text": text,
                            "timestamp": time.time()
                        })
                    
                    await self._set_state(AgentState.IDLE)
                    
                await asyncio.sleep(0.1)
                
            except Exception as e:
                logger.error(f"Listen loop error: {e}")
                await self._set_state(AgentState.ERROR)
                await asyncio.sleep(1)
                
    async def _process_loop(self):
        """Process commands from queue"""
        while self._running:
            try:
                # Get command from queue
                text = await self._command_queue.get()
                
                await self._set_state(AgentState.PROCESSING)
                
                # Process with language model
                command = await self.language_model.process_command(text, self.context)
                
                # Update conversation history
                self.context.conversation_history.append({
                    "user": text,
                    "timestamp": time.time()
                })
                
                # Execute action if confidence is high enough
                if command.confidence > 0.6:
                    await self._set_state(AgentState.EXECUTING)
                    result = await self.action_executor.execute(command, self.context)
                    
                    # Generate response
                    response = await self.language_model.generate_response(command, result)
                    
                    # Speak response
                    await self._set_state(AgentState.SPEAKING)
                    await self.voice_processor.synthesize_speech(response)
                    
                    # Update conversation history
                    self.context.conversation_history.append({
                        "assistant": response,
                        "timestamp": time.time()
                    })
                    
                    self._notify_observers({
                        "type": "action_completed",
                        "command": command.__dict__,
                        "result": result.__dict__,
                        "response": response
                    })
                else:
                    # Low confidence, ask for confirmation
                    await self._set_state(AgentState.WAITING_CONFIRMATION)
                    confirmation_text = f"Tôi không chắc chắn. Bạn có muốn {command.intent} không?"
                    await self.voice_processor.synthesize_speech(confirmation_text)
                    
                await self._set_state(AgentState.IDLE)
                
            except asyncio.QueueEmpty:
                await asyncio.sleep(0.1)
            except Exception as e:
                logger.error(f"Process loop error: {e}")
                await self._set_state(AgentState.ERROR)
                await asyncio.sleep(1)
                
    async def _heartbeat_loop(self):
        """Send periodic heartbeat"""
        while self._running:
            self._notify_observers({
                "type": "heartbeat",
                "state": self.state.value,
                "timestamp": time.time(),
                "queue_size": self._command_queue.qsize()
            })
            await asyncio.sleep(5)
            
    async def process_text_command(self, text: str) -> Dict[str, Any]:
        """Process text command directly (for testing or text input)"""
        await self._command_queue.put(text)
        
        # Wait for processing
        start_time = time.time()
        while time.time() - start_time < 10:  # 10 second timeout
            if self.state == AgentState.IDLE:
                break
            await asyncio.sleep(0.1)
            
        return {
            "success": True,
            "text": text,
            "state": self.state.value
        }

# ==================== WEBSOCKET SERVER ====================

class VoiceAgentServer:
    """WebSocket server for browser communication"""
    
    def __init__(self, agent: VoiceAgent, port: int = 8001):
        self.agent = agent
        self.port = port
        self.clients = set()
        
    async def handle_client(self, websocket, path):
        """Handle WebSocket client connections"""
        self.clients.add(websocket)
        
        try:
            async for message in websocket:
                data = json.loads(message)
                
                if data.get("type") == "voice_command":
                    # Process voice command
                    result = await self.agent.process_text_command(data.get("text", ""))
                    await websocket.send(json.dumps(result))
                    
                elif data.get("type") == "get_state":
                    # Return current state
                    state = {
                        "state": self.agent.state.value,
                        "context": {
                            "page": self.agent.context.current_page,
                            "cart_items": len(self.agent.context.cart_items)
                        }
                    }
                    await websocket.send(json.dumps(state))
                    
        except websockets.exceptions.ConnectionClosed:
            pass
        finally:
            self.clients.remove(websocket)
            
    def observer_callback(self, event: Dict[str, Any]):
        """Broadcast events to all connected clients"""
        message = json.dumps(event)
        asyncio.create_task(self._broadcast(message))
        
    async def _broadcast(self, message: str):
        """Broadcast message to all clients"""
        if self.clients:
            await asyncio.gather(*[client.send(message) for client in self.clients])
            
    async def start_server(self):
        """Start WebSocket server"""
        self.agent.attach_observer(self.observer_callback)
        
        server = await websockets.serve(
            self.handle_client,
            "localhost",
            self.port
        )
        
        logger.info(f"Voice Agent WebSocket server running on port {self.port}")
        
        # Start agent
        agent_task = asyncio.create_task(self.agent.start())
        
        await asyncio.gather(server.wait_closed(), agent_task)

# ==================== MAIN ENTRY POINT ====================

async def main():
    """Main entry point"""
    import os
    from dotenv import load_dotenv
    
    load_dotenv("config.env")
    
    # Initialize agent
    agent = VoiceAgent(
        groq_api_key=os.getenv("GROQ_API_KEY"),
        websocket_url="ws://localhost:8001/ws"
    )
    
    # Start server
    server = VoiceAgentServer(agent, port=8001)
    await server.start_server()

if __name__ == "__main__":
    asyncio.run(main())
