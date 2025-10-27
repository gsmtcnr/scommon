# Interview AI System - PoC

AI-powered interview and ATS (Applicant Tracking System) platform with voice capabilities.

## Overview

This is a Proof of Concept for an intelligent interview system that conducts automated interviews using AI with voice interaction, analyzes candidate responses, and provides comprehensive scoring.

## Features

### Phase 1 (PoC) - COMPLETED
- **AI-Powered Interviews**: Conduct real-time text and voice-based interviews
- **Voice Integration**: Full ElevenLabs integration (TTS + STT)
  - **Text-to-Speech**: Flash v2.5 model (75ms latency)
  - **Speech-to-Text**: Scribe v1 (96.7% accuracy, 99 languages)
- **Automated Analysis**: Azure GPT-4 analyzes candidate responses
- **Scoring System**: Generate comprehensive interview scores and reports
- **Real-time Communication**: SignalR-based real-time chat interface
- **Dual Input**: Support both text and voice inputs
- **Audio Responses**: All AI responses include both text and audio

### Architecture

Built using **Vertical Slice Architecture** with:
- **SCommon Framework**: Custom mediator pattern implementation
- **CQRS**: Command Query Responsibility Segregation
- **Rich Domain Models**: Business logic in domain entities
- **Pipeline Architecture**: Cross-cutting concerns (validation, transaction, logging)

### Tech Stack

- .NET 9
- Entity Framework Core (InMemory for PoC)
- Azure OpenAI (GPT-4)
- **ElevenLabs** (Flash v2.5 TTS + Scribe v1 STT)
- SignalR
- FluentValidation
- Scrutor (Dependency Injection)

## Project Structure

```
interview-ai-system/
├── Domains/              # Domain entities and business logic
│   ├── Candidates/
│   ├── Interviews/
│   └── Templates/
├── Features/             # Vertical slices (Commands/Queries)
│   ├── Commands/
│   │   ├── Candidates/
│   │   ├── Interviews/
│   │   └── Scoring/
│   └── Queries/
│       └── Interviews/
├── Services/             # External integrations
│   ├── AI/              # Azure GPT-4 service
│   └── VoiceProcessing/ # ElevenLabs TTS & STT
├── Controllers/          # API endpoints
├── Hubs/                # SignalR hubs
└── Contexts/            # DbContext
```

## API Endpoints

### Candidates
- `POST /api/candidates` - Create new candidate

### Interviews
- `POST /api/interviews/start` - Start new interview (returns text + audio)
- `POST /api/interviews/message` - Send text message (returns AI response with audio)
- `POST /api/interviews/voice-message` - Send voice message (STT → GPT → TTS)
- `GET /api/interviews/{id}` - Get interview details
- `POST /api/interviews/{id}/score` - Generate interview score

### SignalR Hub
- `/hubs/interview` - Real-time interview communication

## Configuration

Update `appsettings.json` with your credentials:

```json
{
  "AzureOpenAI": {
    "Endpoint": "https://your-resource.openai.azure.com/",
    "ApiKey": "your-api-key",
    "DeploymentName": "gpt-4"
  },
  "ElevenLabs": {
    "ApiKey": "your-elevenlabs-api-key",
    "VoiceId": "21m00Tcm4TlvDq8ikWAM"
  }
}
```

## Voice Flow

### Text Interview Flow
1. User sends text → `POST /api/interviews/message`
2. GPT-4 generates response
3. ElevenLabs TTS converts to audio (Flash v2.5)
4. Returns: `{ text, audioBase64 }`

### Voice Interview Flow
1. User records audio → `POST /api/interviews/voice-message`
2. ElevenLabs Scribe STT transcribes
3. GPT-4 generates response
4. ElevenLabs TTS converts to audio
5. Returns: `{ transcribedText, aiResponse, audioBase64 }`

## Getting Started

1. Update credentials in `appsettings.json`:
   - Azure OpenAI (GPT-4)
   - ElevenLabs API Key
2. Run the project
3. Navigate to `/swagger` for API documentation
4. Create a candidate
5. Start an interview (get audio response)
6. Send text or voice messages
7. Generate score when completed

## Blazor UI (Planned)

A Blazor WebAssembly UI will be created for PoC demonstration:
- Real-time voice recording
- Audio playback of AI responses
- Chat interface
- Interview progress tracking

## Repository Structure

**Note**: This project will be moved to a separate private repository.
- `scommon` → Public (framework)
- `interview-ai-system` → Private (this project)

## Future Phases

- **Phase 2a**: Blazor WebAssembly UI for PoC demo ✅ NEXT
- **Phase 2b**: WebSocket streaming for real-time audio
- **Phase 3**: Teams/Zoom integration for live interviews
- **Phase 4**: Full ATS pipeline (stages, offers, surveys)
- **Phase 5**: Analytics and reporting dashboard
