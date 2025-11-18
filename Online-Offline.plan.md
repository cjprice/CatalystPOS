# Online/Offline Notification System - Current Analysis

## Current Implementation

### SignalR Connection Flow

1. **Initialization (Login)**
   - Current Location: `MainLayout.razor.OnAfterRenderAsync()` (first render only)
   - Proposed Location: `Dashboard.razor.OnInitializedAsync()` (first page after login)
   - Service: `SignalRConnectionService.InitializeAsync(employeeId, baseUrl)`
   - Flow:
     - Creates `HubConnection` to `/hubs/chat`
     - Registers event handlers for `UserOnline`, `UserOffline`, `OnlineUsersList`
     - Starts connection
     - Registers employee via `RegisterEmployee` hub method
     - Requests online users list via `RequestOnlineUsers` hub method
   - Timing: Currently after first render with 300ms delay. Proposed: Immediately when Dashboard loads (guaranteed first page after login)

2. **Server-Side Tracking (ChatHub)**
   - Location: `CatalystPOS/Hubs/ChatHub.cs`
   - Tracks connections:
     - `_connectionToEmployee`: Maps connection ID to employee ID
     - `_employeeToConnections`: Maps employee ID to set of connection IDs
   - Events:
     - `OnConnectedAsync`: Extracts employee ID from context, adds to tracking, broadcasts `UserOnline`
     - `RegisterEmployee`: Explicit registration method, broadcasts `UserOnline`
     - `OnDisconnectedAsync`: Removes connection, broadcasts `UserOffline` if last connection
     - `RequestOnlineUsers`: Returns list of currently online employee IDs

3. **Client-Side Status Tracking**
   - Service: `SignalRConnectionService`
   - Maintains: `_onlineEmployees` HashSet
   - Updates via:
     - `UserOnline` event: Adds employee ID
     - `UserOffline` event: Removes employee ID
     - `OnlineUsersList` event: Replaces entire set
   - Exposes: `IsEmployeeOnline(employeeId)` method

4. **UI Display**
   - Location: `Chat.razor` conversation list
   - Code: `SignalRConnectionService.IsEmployeeOnline(otherParticipant.Id)`
   - CSS: `.online-indicator.online` (green) vs `.online-indicator.offline` (gray)
   - Updates: Via `StateHasChanged()` in event handlers

### Logout Flow

1. **Logout Process**
   - Location: `Logout.razor.OnInitializedAsync()`
   - Action: Calls `AuthService.LogoutAsync()` then navigates to `/login`
   - `AuthService.LogoutAsync()`: Only signs out cookie authentication
   - **Issue**: SignalR connection is NOT explicitly closed

2. **SignalR Disposal**
   - Location: `MainLayout.razor.DisposeAsync()` (or `Logout.razor`)
   - Current: Comment says "SignalRConnectionService is a singleton, so we don't dispose it here"
   - **Issue**: Service is actually `Scoped`, not `Singleton`, so it should be disposed
   - **Issue**: No explicit disconnect/offline notification on logout
   - **Note**: Since service is scoped, it will be disposed automatically when the circuit ends, but we should explicitly disconnect before logout

### Current Issues

1. **No Explicit Logout Handling**
   - SignalR connection remains open until circuit disposal (which may be delayed)
   - No immediate `UserOffline` broadcast when user clicks logout
   - Connection may stay active briefly after logout

2. **Service Lifetime Confusion**
   - `MainLayout.DisposeAsync()` comment incorrectly states service is singleton
   - Service is registered as `Scoped` in `Program.cs`
   - Should be properly disposed on logout

3. **Timing Issues**
   - Online status may not update immediately on login (currently requires MainLayout render, which may have timing issues)
   - No guarantee that offline status is broadcast before navigation away
   - **Solution**: Initialize in Dashboard (guaranteed first page after login)

4. **Connection State**
   - Automatic reconnect may attempt to reconnect after logout
   - No explicit stop/disconnect call before logout

## Requirements for Refactor

1. **On Login**
   - SignalR connection should initialize immediately in Dashboard (first page after login)
   - Employee should be registered and appear online to all users
   - Online indicator should turn green immediately (without requiring chat page navigation)
   - **Implementation**: Move initialization from `MainLayout.OnAfterRenderAsync` to `Dashboard.OnInitializedAsync`

2. **On Logout**
   - SignalR connection should be explicitly closed in `Logout.razor` before authentication logout
   - `UserOffline` event should be broadcast before navigation
   - Connection should be disposed
   - Online indicator should turn gray/offline immediately
   - **Implementation**: Add `DisconnectAsync()` call in `Logout.razor` before `AuthService.LogoutAsync()`

3. **Reliability**
   - Ensure connection state is properly managed
   - Handle edge cases (multiple tabs, connection failures)
   - Prevent memory leaks from undisposed connections
   - Remove SignalR initialization from `MainLayout` (no longer needed)

## Refactor Implementation Plan

### Step 1: Move SignalR Initialization to Dashboard

**File: `CatalystPOS/Components/Pages/Dashboard.razor`**
- Inject `SignalRConnectionService`, `CurrentEmployeeService`, `NavigationManager`
- In `OnInitializedAsync()`, after loading metrics:
  - Check if SignalR is already connected (skip if already initialized)
  - Get `CurrentEmployeeService.CurrentEmployeeId`
  - Call `SignalRConnectionService.InitializeAsync(employeeId, baseUrl)`
  - Wait for connection to establish and employee registration

**File: `CatalystPOS/Components/Layout/MainLayout.razor`**
- Remove SignalR initialization from `OnAfterRenderAsync()`
- Remove or update `DisposeAsync()` comment (service is scoped, not singleton)
- Keep only authentication-related logic

### Step 2: Add Explicit Logout Disconnect

**File: `CatalystPOS/Services/SignalRConnectionService.cs`**
- Add `DisconnectAsync()` method:
  - Check if connection exists and is connected
  - Stop the connection: `await _hubConnection.StopAsync()`
  - Clear `_onlineEmployees` set
  - Set `_isInitialized = false`
  - Optionally: Send explicit disconnect message to hub (for server-side cleanup)

**File: `CatalystPOS/Components/Pages/Logout.razor`**
- Inject `SignalRConnectionService` and `CurrentEmployeeService`
- In `OnInitializedAsync()`, before `AuthService.LogoutAsync()`:
  - Check if SignalR is connected
  - Call `SignalRConnectionService.DisconnectAsync()`
  - Wait for disconnect to complete
  - Then proceed with `AuthService.LogoutAsync()` and navigation

### Step 3: Verify ChatHub Disconnect Handling

**File: `CatalystPOS/Hubs/ChatHub.cs`**
- Verify `OnDisconnectedAsync` properly handles explicit disconnects
- Ensure `UserOffline` is broadcast when last connection for employee is removed
- No changes needed if current implementation is correct

### Files to Modify

1. `CatalystPOS/Components/Pages/Dashboard.razor` - Add SignalR initialization
2. `CatalystPOS/Components/Layout/MainLayout.razor` - Remove SignalR initialization
3. `CatalystPOS/Components/Pages/Logout.razor` - Add SignalR disconnect
4. `CatalystPOS/Services/SignalRConnectionService.cs` - Add `DisconnectAsync()` method

### Testing Checklist

- [ ] User logs in → Redirected to Dashboard → SignalR initializes → Online indicator turns green
- [ ] User navigates to chat page → Online indicators show correctly for all users
- [ ] User clicks logout → SignalR disconnects → `UserOffline` broadcast → Navigate to login
- [ ] Other users see online status update immediately when someone logs in
- [ ] Other users see offline status update immediately when someone logs out
- [ ] Multiple tabs: Closing one tab doesn't mark user offline if other tabs are open
- [ ] Connection failure: User appears offline after connection loss
- [ ] Reconnection: User appears online again after reconnection

