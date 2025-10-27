# Interview AI System - PoC

AI-powered interview and ATS (Applicant Tracking System) platform.

## Overview

This is a Proof of Concept for an intelligent interview system that conducts automated interviews using AI, analyzes candidate responses, and provides scoring.

## Features

### Phase 1 (PoC)
- **AI-Powered Interviews**: Conduct real-time text-based interviews with candidates
- **Automated Analysis**: Azure GPT analyzes candidate responses
- **Scoring System**: Generate comprehensive interview scores and reports
- **Real-time Communication**: SignalR-based real-time chat interface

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
│   ├── AI/              # Azure GPT service
│   └── VoiceProcessing/ # ElevenLabs (future)
├── Controllers/          # API endpoints
├── Hubs/                # SignalR hubs
└── Contexts/            # DbContext
```

## API Endpoints

### Candidates
- `POST /api/candidates` - Create new candidate

### Interviews
- `POST /api/interviews/start` - Start new interview
- `POST /api/interviews/message` - Send message (candidate answer)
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
  }
}
```

## Getting Started

1. Update Azure OpenAI credentials in `appsettings.json`
2. Run the project
3. Navigate to `/swagger` for API documentation
4. Create a candidate
5. Start an interview
6. Send messages to continue the interview
7. Generate score when completed

## Future Phases

- **Phase 2**: Voice integration with ElevenLabs
- **Phase 3**: Teams/Zoom integration for live interviews
- **Phase 4**: Full ATS pipeline (stages, offers, surveys)
- **Phase 5**: Analytics and reporting dashboard
