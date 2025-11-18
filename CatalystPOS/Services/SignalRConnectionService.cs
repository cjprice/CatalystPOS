using Microsoft.AspNetCore.SignalR.Client;

namespace CatalystPOS.Services;

public class SignalRConnectionService : IAsyncDisposable
{
    private HubConnection? _hubConnection;
    private readonly HashSet<long> _onlineEmployees = new();
    private bool _isInitialized = false;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private string? _baseUrl;

    public event Action<long>? UserOnline;
    public event Action<long>? UserOffline;
    public event Action<List<long>>? OnlineUsersListReceived;

    public SignalRConnectionService()
    {
    }

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;
    public IReadOnlySet<long> OnlineEmployees => _onlineEmployees;
    
    private TaskCompletionSource<List<long>>? _onlineUsersListTcs;

    public async Task InitializeAsync(long? employeeId = null, string? baseUrl = null)
    {
        // If already connected and this is the same employee, don't reinitialize
        if (_isInitialized && IsConnected && employeeId.HasValue)
        {
            // Check if this employee is already registered
            lock (_onlineEmployees)
            {
                if (_onlineEmployees.Contains(employeeId.Value))
                {
                    return;
                }
            }
        }

        await _initLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_isInitialized && IsConnected && employeeId.HasValue)
            {
                lock (_onlineEmployees)
                {
                    if (_onlineEmployees.Contains(employeeId.Value))
                    {
                        return;
                    }
                }
            }

            if (_hubConnection == null)
            {
                if (string.IsNullOrEmpty(baseUrl))
                {
                    throw new InvalidOperationException("BaseUrl must be provided when initializing SignalRConnectionService");
                }
                
                _baseUrl = baseUrl.TrimEnd('/');
                _hubConnection = new HubConnectionBuilder()
                    .WithUrl($"{_baseUrl}/hubs/chat")
                    .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) })
                    .Build();

                // Handle user online/offline status
                _hubConnection.On<long>("UserOnline", (empId) =>
                {
                    lock (_onlineEmployees)
                    {
                        _onlineEmployees.Add(empId);
                    }
                    UserOnline?.Invoke(empId);
                });

                _hubConnection.On<long>("UserOffline", (empId) =>
                {
                    lock (_onlineEmployees)
                    {
                        _onlineEmployees.Remove(empId);
                    }
                    UserOffline?.Invoke(empId);
                });

                // Request list of online users when connected
                _hubConnection.On<List<long>>("OnlineUsersList", (onlineUserIds) =>
                {
                    lock (_onlineEmployees)
                    {
                        _onlineEmployees.Clear();
                        foreach (var id in onlineUserIds)
                        {
                            _onlineEmployees.Add(id);
                        }
                    }
                    
                    // Complete the task completion source if waiting
                    _onlineUsersListTcs?.TrySetResult(onlineUserIds);
                    _onlineUsersListTcs = null;
                    
                    OnlineUsersListReceived?.Invoke(onlineUserIds);
                });
            }

            if (_hubConnection.State == HubConnectionState.Disconnected)
            {
                await _hubConnection.StartAsync();

                // Wait for connection to fully establish
                int retries = 0;
                while (_hubConnection.State != HubConnectionState.Connected && retries < 10)
                {
                    await Task.Delay(100);
                    retries++;
                }
            }

            if (_hubConnection.State == HubConnectionState.Connected)
            {
                // Register the employee if provided
                if (employeeId.HasValue)
                {
                    try
                    {
                        await _hubConnection.SendAsync("RegisterEmployee", employeeId.Value);
                        // Wait a bit to ensure registration completes and server processes it
                        await Task.Delay(200);
                    }
                    catch (Exception)
                    {
                        // Silently handle registration errors
                    }
                }

                // Request list of online users
                try
                {
                    _onlineUsersListTcs = new TaskCompletionSource<List<long>>();
                    await _hubConnection.SendAsync("RequestOnlineUsers");
                    
                    // Wait for response with timeout
                    var timeoutTask = Task.Delay(1000);
                    var completedTask = await Task.WhenAny(_onlineUsersListTcs.Task, timeoutTask);
                    if (completedTask == _onlineUsersListTcs.Task)
                    {
                        await _onlineUsersListTcs.Task;
                    }
                    _onlineUsersListTcs = null;
                }
                catch (Exception)
                {
                    _onlineUsersListTcs = null;
                }
            }

            _isInitialized = true;
        }
        catch (Exception)
        {
            // Silently handle initialization errors
        }
        finally
        {
            _initLock.Release();
        }
    }

    public bool IsEmployeeOnline(long employeeId)
    {
        lock (_onlineEmployees)
        {
            return _onlineEmployees.Contains(employeeId);
        }
    }

    public HubConnection? GetConnection()
    {
        return _hubConnection;
    }
    
    public async Task RequestOnlineUsersAsync()
    {
        if (_hubConnection == null || _hubConnection.State != HubConnectionState.Connected)
        {
            return;
        }
        
        try
        {
            _onlineUsersListTcs = new TaskCompletionSource<List<long>>();
            await _hubConnection.SendAsync("RequestOnlineUsers");
            
            // Wait for response with timeout
            var timeoutTask = Task.Delay(1000);
            var completedTask = await Task.WhenAny(_onlineUsersListTcs.Task, timeoutTask);
            if (completedTask == _onlineUsersListTcs.Task)
            {
                await _onlineUsersListTcs.Task;
            }
            _onlineUsersListTcs = null;
        }
        catch (Exception)
        {
            _onlineUsersListTcs = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
        _initLock.Dispose();
    }
}

