# MCC Video Call Module 🏥🎥

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Angular](https://img.shields.io/badge/Angular-17-DD0031?logo=angular)](https://angular.io/)
[![Docker](https://img.shields.io/badge/Docker-Ready-2496ED?logo=docker)](https://www.docker.com/)
[![SQL Server](https://img.shields.io/badge/SQL_Server-2022-CC2927?logo=microsoft-sql-server)](https://www.microsoft.com/sql-server)
[![SignalR](https://img.shields.io/badge/SignalR-Real--time-512BD4)](https://dotnet.microsoft.com/apps/aspnet/signalr)
[![WebRTC](https://img.shields.io/badge/WebRTC-P2P_Video-333333?logo=webrtc)](https://webrtc.org/)

**نظام مكالمات فيديو طبي متكامل بين الدكتور والمريض**

Video Call Module for Healthcare/HIS systems. Callable from any external application using `patientId` + `doctorId`.

---

## 📑 جدول المحتويات | Table of Contents

- [نظرة عامة | Overview](#-نظرة-عامة--overview)
- [المميزات | Features](#-المميزات--features)
- [هيكل المشروع | Project Structure](#-هيكل-المشروع--project-structure)
- [التقنيات | Tech Stack](#-التقنيات--tech-stack)
- [قاعدة البيانات | Database Schema](#-قاعدة-البيانات--database-schema)
- [API Reference](#-api-reference)
- [طريقة التشغيل | Setup](#-طريقة-التشغيل--setup)
  - [تشغيل محلي | Local Run](#1-تشغيل-محلي--local-run)
  - [تشغيل بـ Docker | Docker Run](#2-تشغيل-بـ-docker--docker-run)
- [استدعاء من تطبيق خارجي | External Integration](#-استدعاء-من-تطبيق-خارجي--external-integration)
- [سير المكالمة | Call Flow](#-سير-المكالمة--call-flow)
- [WebRTC Streaming](#-webrtc-streaming-flow)
- [SignalR Events](#-signalr-events)
- [نظام التسجيل | Recording System](#-نظام-التسجيل--recording-system)
- [نظام المحادثة | Chat System](#-نظام-المحادثة--chat-system)
- [الأمان | Security](#-الأمان--security)
- [قواعد العمل | Business Rules](#-قواعد-العمل--business-rules)
- [Video Providers](#-video-providers)
- [Deployment Docker](#-deployment-docker)
- [حالات المكالمة | Call Statuses](#-حالات-المكالمة--call-statuses)

---

## 📖 نظرة عامة | Overview

موديول مستقل لإدارة مكالمات الفيديو بين الدكتور والمريض داخل نظام Healthcare/HIS. يمكن لأي تطبيق خارجي (Patient Portal, Doctor Portal, HIS Dashboard, Mobile App, Appointment System, Emergency System) إنشاء مكالمة فيديو بمجرد إرسال `patientId` و `doctorId`.

### Example External Call

```json
POST /api/video-calls/create
{
  "patientId": "160401",
  "doctorId": "2140",
  "hospitalId": "1882",
  "sourceApp": "HISDashboard",
  "reason": "Follow-up consultation"
}
```

**Response:**
```json
{
  "success": true,
  "callSessionId": "VC-20260524-00001",
  "doctorJoinUrl": "http://localhost:9901/join?token=...",
  "patientJoinUrl": "http://localhost:9901/join?token=...",
  "status": "Created"
}
```

---

## ✨ المميزات | Features

| الميزة | الوصف |
|--------|-------|
| 🎥 **WebRTC Video** | فيديو P2P مباشر بين الدكتور والمريض بدون سيرفر وسيط |
| 🔒 **Secure Tokens** | توكنز مشفرة AES-256 مع صلاحية محددة لكل مشارك |
| 📡 **Real-time (SignalR)** | تحديثات لحظية لكل الأحداث (انضمام، خروج، بدء، إنهاء) |
| 💬 **Chat System** | محادثة نصية داخل المكالمة مع حفظ جميع الرسائل |
| ⏺️ **Recording** | تسجيل الصوت والفيديو أثناء المكالمة (MediaRecorder API) |
| 📋 **Audit Logging** | تسجيل كل حدث في قاعدة البيانات (VideoCallEvents) |
| 🔄 **Provider Abstraction** | دعم WebRTC, Twilio, Agora, Azure ACS, Jitsi |
| 🐳 **Docker Ready** | docker-compose كامل (SQL Server + API + Frontend + Nginx) |
| ✅ **Validation** | تحقق من صلاحية الدكتور-المريض، منع التكرار، صلاحية الروابط |
| 💚 **Health Check** | `/health` endpoint لمراقبة حالة الخدمة |

---

## 📁 هيكل المشروع | Project Structure

```
MCCVedioCall/
│
├── MCCVideoCall.sln                          # Solution file
├── .gitignore
│
├── database/
│   └── VideoCallSchema.sql                   # Full SQL Server schema (5 tables + indexes)
│
├── docker/
│   ├── Dockerfile                             # Combined build (backend + frontend)
│   ├── Dockerfile.backend                     # .NET API build
│   ├── Dockerfile.frontend                    # Angular + Nginx build
│   ├── docker-compose.yml                     # SQL Server + API + Frontend + Nginx
│   ├── docker-compose.dev.yml                 # Development overrides
│   ├── nginx.conf                             # Reverse proxy (production)
│   ├── nginx.frontend.conf                    # Frontend Nginx proxy
│   ├── deploy.ps1                             # PowerShell deploy script
│   ├── .env.example                           # Environment variables template
│   └── .env                                   # Active environment config
│
├── docs/
│   └── IntegrationGuide.md                    # Full integration documentation
│
├── src/MCCVideoCall.API/                      # .NET 8 Backend
│   ├── Program.cs                             # Main entry + DI wiring
│   ├── appsettings.json                       # Configuration
│   ├── MCCVideoCall.API.csproj                # Project file
│   │
│   ├── Controllers/
│   │   └── VideoCallsController.cs            # 17 API endpoints
│   │
│   ├── Services/
│   │   ├── VideoCallService.cs                # Core orchestrator
│   │   ├── VideoCallTokenService.cs           # AES-256 token encryption
│   │   ├── VideoCallNotificationService.cs    # SignalR notifications
│   │   ├── ExternalSystemValidator.cs         # Doctor/patient validation
│   │   ├── RecordingService.cs                # Recording management
│   │   └── ChatService.cs                     # Chat message management
│   │
│   ├── Providers/
│   │   ├── IVideoCallProvider.cs              # Abstract interface
│   │   ├── MockVideoCallProvider.cs           # Dev/test provider
│   │   └── ExternalVideoProviders.cs          # Twilio + Agora implementations
│   │
│   ├── Repositories/
│   │   └── VideoCallRepository.cs             # EF Core data access
│   │
│   ├── Hubs/
│   │   └── VideoCallHub.cs                    # SignalR hub (12 events)
│   │
│   ├── Models/
│   │   ├── VideoCallSession.cs                # Main session entity
│   │   ├── VideoCallParticipant.cs            # Participant + VideoCallEvent entities
│   │   └── CallRecording.cs                   # Recording + Chat + Event types
│   │
│   ├── DTOs/
│   │   ├── VideoCallDtos.cs                   # All API request/response DTOs
│   │   └── RecordingChatDtos.cs               # Recording + Chat DTOs
│   │
│   ├── Data/
│   │   └── VideoCallDbContext.cs              # EF Core DbContext
│   │
│   ├── BackgroundServices/
│   │   └── SessionExpiryBackgroundService.cs   # Auto-expire sessions
│   │
│   └── Middleware/
│       └── ExceptionHandlingMiddleware.cs      # Global error handler
│
└── frontend/                                   # Angular 17 Frontend
    ├── angular.json
    ├── package.json
    ├── tsconfig.json
    ├── proxy.conf.json                        # Dev proxy to backend
    │
    └── src/
        ├── index.html
        ├── main.ts
        ├── styles.css
        │
        └── app/
            ├── app.component.ts                # Main orchestrator
            ├── app.component.html
            ├── app.component.css
            ├── app.module.ts
            ├── app-routing.module.ts
            │
            ├── models/
            │   └── video-call.models.ts        # All TypeScript interfaces
            │
            ├── services/
            │   ├── video-call-api.service.ts   # HTTP API client
            │   └── video-call-signalr.service.ts # SignalR client
            │
            └── components/
                ├── waiting-room/               # Waiting screen (status, participants)
                │   ├── waiting-room.component.ts
                │   ├── waiting-room.component.html
                │   └── waiting-room.component.css
                │
                ├── video-call/                 # Active call screen (WebRTC video)
                │   ├── video-call.component.ts  # WebRTC + MediaRecorder + controls
                │   ├── video-call.component.html
                │   └── video-call.component.css
                │
                ├── chat-panel/                 # Chat sidebar
                │   ├── chat-panel.component.ts
                │   ├── chat-panel.component.html
                │   └── chat-panel.component.css
                │
                └── call-end/                   # Call summary screen
                    ├── call-end.component.ts
                    ├── call-end.component.html
                    └── call-end.component.css
```

---

## 🛠 التقنيات | Tech Stack

| Layer | Technology |
|-------|-----------|
| **Backend** | .NET 8 Web API, Entity Framework Core 8 |
| **Database** | SQL Server 2022 (with InMemory fallback) |
| **Frontend** | Angular 17, TypeScript 5.3 |
| **Real-time** | SignalR (WebSocket) |
| **Video** | WebRTC (P2P) with STUN/TURN |
| **Recording** | MediaRecorder API (client-side) |
| **Auth** | JWT Bearer Tokens |
| **Encryption** | AES-256 (CBC mode) for join tokens |
| **Container** | Docker + Docker Compose |
| **Proxy** | Nginx (reverse proxy + SSL termination) |
| **Logging** | Serilog (Console + File) |

---

## 🗄 قاعدة البيانات | Database Schema

### ERD Diagram

```
┌─────────────────────────────┐
│      VideoCallSessions      │  ← المكالمة الرئيسية
├─────────────────────────────┤
│ PK  CallSessionId           │
│     RoomId, PatientId       │
│     DoctorId, HospitalId    │
│     AppointmentId, SourceApp│
│     Reason, Status          │
│     CreatedAt, StartedAt    │
│     EndedAt, ExpiresAt      │
│     DurationInSeconds       │
└──────┬──────────────────────┘
       │
       │ 1:N
       ▼
┌─────────────────────────────┐
│    VideoCallParticipants    │  ← المشاركون (دكتور/مريض)
├─────────────────────────────┤
│ FK  CallSessionId           │
│ UN  JoinToken (AES-256)     │
│     ParticipantId, Type     │
│     DisplayName, JoinedAt   │
│     LeftAt, IsOnline        │
│     LastHeartbeat           │
└─────────────────────────────┘

┌─────────────────────────────┐
│      VideoCallEvents        │  ← سجل الأحداث والتدقيق
├─────────────────────────────┤
│ FK  CallSessionId           │
│     EventType, EventData    │
│     CreatedAt               │
└─────────────────────────────┘

┌─────────────────────────────┐
│       CallRecordings        │  ← التسجيلات
├─────────────────────────────┤
│ FK  CallSessionId           │
│     RecordingType (Audio/   │
│     Video/Screen)           │
│     RecordedBy, FilePath    │
│     FileSize, Duration      │
│     Status                  │
└─────────────────────────────┘

┌─────────────────────────────┐
│      CallChatMessages       │  ← رسائل المحادثة
├─────────────────────────────┤
│ FK  CallSessionId           │
│     SenderId, SenderType    │
│     Message, MessageType    │
│     AttachmentUrl, IsRead   │
│     SentAt                  │
└─────────────────────────────┘
```

### Script Location

```bash
database/VideoCallSchema.sql
```

Run manually:
```sql
sqlcmd -S localhost -U sa -P 'YourPassword' -i database/VideoCallSchema.sql
```

Or auto-applied via Docker (mounted in `docker-compose.yml`).

---

## 📡 API Reference

### Base URL
```
http://localhost:9900/api/video-calls
```

### All Endpoints

| Method | Endpoint | Auth | Description |
|--------|----------|------|-------------|
| **POST** | `/create` | Optional | إنشاء مكالمة فيديو جديدة |
| **POST** | `/join` | No | الانضمام للمكالمة باستخدام Token |
| **POST** | `/end` | Yes | إنهاء المكالمة |
| **POST** | `/cancel` | Yes | إلغاء المكالمة قبل البدء |
| **POST** | `/reject` | Yes | رفض المكالمة |
| **POST** | `/heartbeat` | No | تحديث حالة الاتصال |
| **GET** | `/{callSessionId}` | Yes | تفاصيل جلسة المكالمة |
| **GET** | `/by-patient/{patientId}` | Yes | مكالمات المريض |
| **GET** | `/by-doctor/{doctorId}` | Yes | مكالمات الدكتور |
| **GET** | `/history` | Yes | سجل المكالمات (بحث) |
| **POST** | `/recording/start` | Yes | بدء تسجيل الصوت/الفيديو |
| **POST** | `/recording/stop` | Yes | إيقاف التسجيل |
| **POST** | `/recording/upload` | Yes | رفع ملف التسجيل |
| **GET** | `/{id}/recordings` | Yes | قائمة التسجيلات |
| **GET** | `/{id}/recordings/{rid}/download` | Yes | تحميل التسجيل |
| **POST** | `/chat/send` | No | إرسال رسالة محادثة |
| **GET** | `/{id}/chat/messages` | Yes | استرجاع رسائل المحادثة |

### Swagger
```
http://localhost:9900/swagger
```

---

## 🚀 طريقة التشغيل | Setup

### المتطلبات | Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (للتشغيل بالحاويات)
- [SQL Server](https://www.microsoft.com/sql-server) (اختياري - يوجد InMemory fallback)

---

### 1. تشغيل محلي | Local Run

#### الخطوة 1: تشغيل الـ Backend

```powershell
# الدخول لمجلد المشروع
cd src\MCCVideoCall.API

# استعادة الحزم
dotnet restore

# تشغيل (مع InMemory Database للتطوير)
dotnet run

# التطبيق يعمل على:
# http://localhost:5000 (افتراضي)
# Swagger: http://localhost:5000/swagger
# Health:  http://localhost:5000/health
```

#### الخطوة 2: تشغيل الـ Frontend

```powershell
# في Terminal آخر
cd frontend

# تثبيت الحزم
npm install

# تشغيل (مع Proxy للـ Backend)
npm start

# التطبيق يعمل على:
# http://localhost:4200
# يستخدم proxy.conf.json لتوجيه /api و /hubs للـ Backend
```

#### الخطوة 3: اختبار المكالمة

```powershell
# إنشاء مكالمة
$body = '{"patientId":"P001","doctorId":"D001","hospitalId":"H001","sourceApp":"Test","reason":"Test call"}'
$r = Invoke-RestMethod -Uri "http://localhost:5000/api/video-calls/create" -Method Post -Body $body -ContentType "application/json"

# فتح الروابط
Write-Host "Doctor:  $($r.doctorJoinUrl)"
Write-Host "Patient: $($r.patientJoinUrl)"
```

---

### 2. تشغيل بـ Docker | Docker Run

#### الخطوة 1: إعداد البيئة

```powershell
cd docker

# نسخ ملف البيئة (إذا لم يكن موجوداً)
Copy-Item .env.example .env
```

#### الخطوة 2: بناء وتشغيل

```powershell
# بناء كل الحاويات
docker compose build

# تشغيل
docker compose up -d

# المنافذ بعد التشغيل:
# API:      http://localhost:9900
# Frontend: http://localhost:9901
# SQL:      localhost:9902
# Swagger:  http://localhost:9900/swagger
# Health:   http://localhost:9900/health
```

#### أوامر مفيدة

```powershell
# حالة الحاويات
docker compose ps

# سجلات
docker compose logs -f backend
docker compose logs -f frontend

# إيقاف
docker compose down

# إيقاف مع حذف البيانات
docker compose down -v

# إعادة بناء backend فقط
docker compose build --no-cache backend
docker compose up -d --force-recreate backend
```

---

## 🔗 استدعاء من تطبيق خارجي | External Integration

### سير التكامل | Integration Flow

```
External App                     Video Call API                  Browser
───────────                     ──────────────                  ───────
     │                                │                            │
     │  1. POST /create              │                            │
     │  {patientId, doctorId, ...}   │                            │
     │──────────────────────────────►│                            │
     │                                │                            │
     │  2. Response:                 │                            │
     │  {doctorJoinUrl,              │                            │
     │   patientJoinUrl}             │                            │
     │◄──────────────────────────────│                            │
     │                                │                            │
     │  3. Open join URL in browser  │                            │
     │───────────────────────────────────────────────────────────►│
     │                                │                            │
     │                                │  4. POST /join {token}    │
     │                                │◄───────────────────────────│
     │                                │                            │
     │                                │  5. SignalR connection    │
     │                                │◄══════════════════════════►│
     │                                │                            │
     │                                │  6. WebRTC P2P Video      │
     │                                │    (direct browser-to-    │
     │                                │     browser, no server)    │
     │                                │                            │
     │                                │  7. POST /end             │
     │                                │◄───────────────────────────│
     │                                │                            │
     │  8. GET /history              │                            │
     │──────────────────────────────►│                            │
     │◄──────────────────────────────│                            │
```

### مثال: استدعاء من Patient Portal

```javascript
// JavaScript - أي تطبيق خارجي
async function startVideoCall(patientId, doctorId, hospitalId) {
  const res = await fetch('http://localhost:9900/api/video-calls/create', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      patientId,
      doctorId,
      hospitalId,
      sourceApp: 'PatientPortal',
      reason: 'Online consultation'
    })
  });

  const data = await res.json();
  if (data.success) {
    // يفتح نافذة المكالمة للمريض
    window.open(data.patientJoinUrl, 'VideoCall', 'width=1024,height=768');
  }
}
```

### مثال: استدعاء من تطبيق .NET

```csharp
using var http = new HttpClient();
var request = new
{
    patientId = "160401",
    doctorId = "2140",
    hospitalId = "1882",
    sourceApp = "HISDashboard",
    reason = "Consultation"
};

var content = new StringContent(
    JsonSerializer.Serialize(request),
    Encoding.UTF8,
    "application/json");

var response = await http.PostAsync(
    "http://localhost:9900/api/video-calls/create", content);

var result = JsonSerializer.Deserialize<CreateVideoCallResponse>(
    await response.Content.ReadAsStringAsync());
```

---

## 📞 سير المكالمة | Call Flow

```
[إنشاء المكالمة]                       [الانضمام]                    [المكالمة]
Create Call                            Join Call                     Active

    │                                      │                           │
    ▼                                      ▼                           ▼
┌─────────┐                          ┌─────────┐                 ┌─────────┐
│ Created │──── Patient clicks ──────►│ Waiting │                 │         │
│         │     join link             │  For    │                 │         │
│         │                          │ Doctor  │                 │         │
│         │◄─── Doctor clicks ──────│         │                 │         │
│         │     join link             │         │                 │         │
└─────────┘                          └────┬────┘                 │         │
                                          │ Both joined           │         │
                                          ▼                       │         │
                                     ┌──────────┐                │ In      │
                                     │   Call   │───────────────►│Progress │
                                     │ Started  │                │         │
                                     └──────────┘                │         │
                                                                  │         │
                                          ┌──────────┐           │         │
                                          │   Call   │◄──────────│         │
                                          │  Ended   │           │         │
                                          └──────────┘           └─────────┘
```

---

## 🎥 WebRTC Streaming Flow

```
Dr. Browser                                Patient Browser
───────────                                ────────────────

1. getUserMedia() ───► localStream         1. getUserMedia() ───► localStream
      (كاميرا + ميكروفون)                        (كاميرا + ميكروفون)

2. new RTCPeerConnection()                 2. new RTCPeerConnection()
      (STUN: stun.l.google.com:19302)            (STUN: stun.l.google.com:19302)

3. addTrack(localStream) ──► PC            3. addTrack(localStream) ──► PC

4. createOffer() ──► setLocalDesc()        4. setRemoteDesc(offer)
        │                                        │
        │──── SDP Offer ──► SignalR ──►───────────┘
        │                                        │
        │                                 5. createAnswer()
        │                                        │
        │◄─── SDP Answer ─◄ SignalR ◄───────────┘
        │
6. ICE Candidates تبادل ──►◄── SignalR ──►◄── ICE Candidates تبادل

═══════════════ P2P Connection Established (UDP) ═══════════════

7. الفيديو ينتقل مباشرة بين المتصفحين - بدون مرور على السيرفر

Browser A ◄═══════════════ DIRECT VIDEO/AUDIO ═══════════════► Browser B
```

**ملاحظة هامة**: السيرفر لا يمرر الفيديو أبداً. SignalR يستخدم فقط لتبادل إشارات الاتصال (Signaling).

---

## 📡 SignalR Events

| Event | Direction | Payload | الوصف |
|-------|-----------|---------|-------|
| `VideoCallCreated` | Server→Client | `{callSessionId, patientId, doctorId}` | تم إنشاء جلسة جديدة |
| `ParticipantJoined` | Server→Client | `{callSessionId, participantId, participantType}` | انضم مشارك |
| `ParticipantLeft` | Server→Client | `{callSessionId, participantId, participantType}` | غادر مشارك |
| `CallStarted` | Server→Client | `{callSessionId}` | بدأت المكالمة (الطرفان موجودان) |
| `CallEnded` | Server→Client | `{callSessionId, reason}` | انتهت المكالمة |
| `CallRejected` | Server→Client | `{callSessionId, rejectedBy}` | تم رفض المكالمة |
| `CallExpired` | Server→Client | `{callSessionId}` | انتهت صلاحية الجلسة |
| `ConnectionLost` | Server→Client | `{callSessionId, participantId}` | انقطع اتصال مشارك |
| `ChatMessageReceived` | Server→Client | `{callSessionId, senderId, message, ...}` | رسالة محادثة جديدة |
| `RecordingStarted` | Server→Client | `{recordingId, recordingType, recordedBy}` | بدأ التسجيل |
| `RecordingStopped` | Server→Client | `{recordingId, durationSeconds}` | توقف التسجيل |
| `UserTyping` | Client→Client | `{participantId, isTyping}` | أحد الطرفين يكتب |
| `PeerHeartbeat` | Client→Client | `{callSessionId, participantId}` | نبضة اتصال |
| `SendSignal` | Client→Server | WebRTC SDP/ICE data | توجيه إشارات WebRTC |
| `ReceiveSignal` | Server→Client | WebRTC SDP/ICE data | استقبال إشارات WebRTC |

### Hub URL
```
ws://localhost:9900/hubs/videocall
```

---

## ⏺️ نظام التسجيل | Recording System

### كيفية عمل التسجيل

```
1. المستخدم يضغط زر "Audio Rec" أو "Video Rec"
2. MediaRecorder API تبدأ التسجيل من الـ MediaStream المحلي
3. كل ثانية يتم تجميع chunks في الذاكرة
4. عند الضغط على الإيقاف:
   a. الـ chunks تدمج في Blob واحد
   b. Blob يرفع للسيرفر عبر Upload Recording API (chunked upload)
   c. السيرفر يحفظ الملف في مجلد Recordings/
   d. الحالة تتغير إلى Ready
5. يمكن تحميل التسجيل لاحقاً عبر Download API
```

### API

```http
# بدء تسجيل
POST /api/video-calls/recording/start
{ "callSessionId": "...", "recordedBy": "D001", "recordedByType": "Doctor", "recordingType": "Video" }

# إيقاف تسجيل
POST /api/video-calls/recording/stop
{ "recordingId": 1 }

# رفع ملف التسجيل (chunks)
POST /api/video-calls/recording/upload
Content-Type: multipart/form-data
recordingId=1&chunkIndex=0&totalChunks=5&chunk=@file.webm

# تحميل التسجيل
GET /api/video-calls/{callSessionId}/recordings/{recordingId}/download
```

### صيغ التسجيل
- **Video**: `video/webm` (VP8/VP9 codec)
- **Audio**: `audio/webm` (Opus codec)

---

## 💬 نظام المحادثة | Chat System

### كيفية عمل المحادثة

```
1. المستخدم يكتب رسالة في الشات بانل
2. POST /api/video-calls/chat/send → يحفظ الرسالة في قاعدة البيانات
3. SignalR يبث ChatMessageReceived للطرف الآخر مباشرة
4. الطرف الآخر تظهر له الرسالة فوراً في الشات بانل
5. يمكن استرجاع جميع الرسائل لاحقاً
```

### API

```http
# إرسال رسالة
POST /api/video-calls/chat/send
{
  "callSessionId": "VC-20260524-00001",
  "senderId": "D001",
  "senderType": "Doctor",
  "senderName": "Dr. Ahmed",
  "message": "Hello, how are you feeling today?",
  "messageType": "Text"
}

# استرجاع الرسائل
GET /api/video-calls/{callSessionId}/chat/messages?page=1&pageSize=50

# تعليم كمقروء
POST /api/video-calls/{callSessionId}/chat/read
{ "participantId": "D001" }
```

### أنواع الرسائل
- `Text` - رسالة نصية عادية
- `Image` - صورة (مع attachmentUrl)
- `File` - ملف (مع attachmentUrl + attachmentName)
- `System` - رسالة نظام (انضمام/خروج/إنهاء)

---

## 🔒 الأمان | Security

| الإجراء | التفاصيل |
|---------|---------|
| **HTTPS** | إجباري في الإنتاج (Nginx SSL termination) |
| **JWT Auth** | Bearer Token للـ API المحمية |
| **Token Encryption** | AES-256 CBC لتشفير توكنز الانضمام |
| **Token Expiry** | صلاحية 30 دقيقة للتوكن |
| **Role-bound Tokens** | توكن الدكتور لا يصلح للمريض والعكس |
| **No ID Leakage** | PatientId/DoctorId لا يظهران في الرابط مباشرة |
| **Audit Trail** | كل حدث يسجل في VideoCallEvents |
| **CORS** | يسمح فقط بالنطاقات المحددة |
| **Rate Limiting** | عبر Nginx (100 طلب/دقيقة) |
| **SQL Injection** | محمي عبر EF Core Parameterized Queries |

### هيكل الـ Token المشفر

```json
{
  "CallSessionId": "VC-20260524-00001",
  "ParticipantId": "D001",
  "ParticipantType": "Doctor",
  "ExpiresAt": "2026-05-24T16:00:00Z",
  "Nonce": "a1b2c3d4e5f6..."
}
```

يتم تشفير هذا الـ JSON بـ AES-256 CBC ثم تحويله إلى URL-safe Base64 (`-` بدل `+`، `_` بدل `/`).

---

## 📋 قواعد العمل | Business Rules

| # | القاعدة | الوصف |
|---|---------|-------|
| BR-01 | التحقق من الدكتور | لا يتم إنشاء مكالمة إذا كان الدكتور غير موجود |
| BR-02 | التحقق من المريض | لا يتم إنشاء مكالمة إذا كان المريض غير موجود |
| BR-03 | صلاحية الدكتور-المريض | يجب أن يكون للدكتور صلاحية على المريض |
| BR-04 | منع التكرار | لا يمكن إنشاء مكالمتين نشطتين لنفس الدكتور والمريض |
| BR-05 | ربط بالموعد | يمكن ربط المكالمة بموعد Appointment |
| BR-06 | صلاحية الرابط | كل رابط له مدة صلاحية (افتراضي 30 دقيقة) |
| BR-07 | انتهاء تلقائي | الجلسات منتهية الصلاحية تتحول إلى Expired |
| BR-08 | بدء المكالمة | تتحول الحالة إلى InProgress عند دخول الطرفين |
| BR-09 | إنهاء المكالمة | تتحول إلى Completed أو Disconnected حسب الحالة |
| BR-10 | تسجيل المدة | يتم حفظ DurationInSeconds عند انتهاء المكالمة |
| BR-11 | تسجيل المصدر | يتم حفظ SourceApp (اسم التطبيق طالب المكالمة) |
| BR-12 | تسجيل الأحداث | كل حدث يسجل في VideoCallEvents |

---

## 🎬 Video Providers

الموديول يدعم تبديل مزود الفيديو بسهولة عبر `appsettings.json` أو متغيرات البيئة:

### Provider: mock (للتطوير - الافتراضي)
```json
{ "VideoCall": { "Provider": "mock" } }
```

### Provider: twilio
```json
{
  "VideoCall": { "Provider": "twilio" },
  "VideoProviders": {
    "Twilio": {
      "AccountSid": "ACxxxxxx",
      "ApiKey": "SKxxxxxx",
      "ApiSecret": "xxxxxx"
    }
  }
}
```

### Provider: agora
```json
{
  "VideoCall": { "Provider": "agora" },
  "VideoProviders": {
    "Agora": {
      "AppId": "your_app_id",
      "AppCertificate": "your_certificate"
    }
  }
}
```

### إضافة Provider جديد

```csharp
public class JitsiVideoProvider : IVideoCallProvider
{
    public Task<CreateRoomResult> CreateRoomAsync(CreateRoomRequest request) { ... }
    public Task<string> GenerateParticipantTokenAsync(string roomId, string participantId, string role) { ... }
    public Task<bool> EndRoomAsync(string roomId) { ... }
    public Task<bool> IsRoomActiveAsync(string roomId) { ... }
}
```

ثم التسجيل في `Program.cs`:
```csharp
case "jitsi":
    builder.Services.AddScoped<IVideoCallProvider, JitsiVideoProvider>();
    break;
```

---

## 🐳 Deployment Docker

### Ports

| Service | External Port | Internal Port |
|---------|--------------|---------------|
| API | 9900 | 80 |
| Frontend | 9901 | 80 |
| SQL Server | 9902 | 1433 |

### Environment Variables (`.env`)

```env
# Database
DB_PASSWORD=VideoCall@Pass123

# JWT
JWT_KEY=ProductionJwtKey-Must-Be-32-Bytes-Or-More-Long!!

# Video Provider: mock | twilio | agora
VIDEO_PROVIDER=mock

# Token Encryption Key (32+ characters)
TOKEN_KEY=ProdEncryptionKey-32BytesLongChange!

# Base URL for join links
BASE_URL=http://localhost:9901

# CORS
CORS_ORIGINS=http://localhost:9901,http://localhost:9900

# Ports
API_PORT=9900
FRONTEND_PORT=9901
SQL_PORT=9902
```

### Production Deployment

```powershell
# 1. إعداد الشهادات
mkdir docker\certs
# ضع fullchain.pem و privkey.pem في docker\certs\

# 2. تشغيل مع nginx reverse proxy
docker compose --profile production up -d

# هذا يشغل:
# - SQL Server (port 9902)
# - Backend API (port 9900)
# - Frontend (port 9901)
# - Nginx Reverse Proxy (port 80/443 مع SSL)
```

---

## 📊 حالات المكالمة | Call Statuses

| الحالة | الوصف | الانتقال |
|--------|-------|----------|
| `Created` | تم إنشاء الجلسة | → WaitingForDoctor/Patient |
| `WaitingForDoctor` | المريض دخل وينتظر الدكتور | → InProgress |
| `WaitingForPatient` | الدكتور دخل وينتظر المريض | → InProgress |
| `InProgress` | الطرفان داخل المكالمة | → Completed/Disconnected |
| `Completed` | انتهت المكالمة بنجاح | (نهائية) |
| `Cancelled` | تم إلغاء المكالمة | (نهائية) |
| `Rejected` | تم رفض المكالمة | (نهائية) |
| `Expired` | انتهت صلاحية الرابط | (نهائية) |
| `Failed` | فشل إنشاء المكالمة | (نهائية) |
| `Disconnected` | انقطع الاتصال | (نهائية) |

---

## 🔑 Environment Variables Reference

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string | InMemory DB |
| `Jwt__Key` | JWT signing key (32+ chars) | Dev key |
| `Jwt__Issuer` | JWT issuer | MCCVideoCall |
| `Jwt__Audience` | JWT audience | MCCVideoCall |
| `VideoCall__Provider` | Video provider | mock |
| `VideoCall__TokenEncryptionKey` | AES encryption key (32 bytes) | Dev key |
| `VideoCall__TokenExpiryMinutes` | Join token expiry | 30 |
| `VideoCall__SessionExpiryMinutes` | Session expiry | 30 |
| `VideoCall__BaseUrl` | Base URL for join links | http://localhost:9901 |
| `VideoCall__RecordingStoragePath` | Recording file storage path | Recordings/ |
| `Cors__AllowedOrigins` | Allowed CORS origins | * |
| `VIDEO_CALL_BASE_URL` | Alternative base URL env var | - |

---

## 🧪 Testing

### Create a test call

```powershell
curl -X POST http://localhost:9900/api/video-calls/create `
  -H "Content-Type: application/json" `
  -d '{"patientId":"P001","doctorId":"D001","hospitalId":"H001","sourceApp":"Test","reason":"Test"}'
```

### Health check

```powershell
curl http://localhost:9900/health
```

### Expected health response

```json
{
  "status": "healthy",
  "timestamp": "2026-05-24T12:00:00Z",
  "version": "1.0.0",
  "provider": "MOCK"
}
```

---

## 📝 License

Internal Healthcare System Module. All rights reserved.

---

## 🤝 Support

For issues or feature requests, please open an issue on GitHub:
https://github.com/shenawy2020/VedioCall/issues
