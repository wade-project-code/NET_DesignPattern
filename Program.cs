using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

#region 第一部分：展示沒有依賴注入時的問題

Console.WriteLine("=== 第一部分：展示沒有依賴注入時的問題 ===");

// 沒有依賴注入的問題範例
var badUserService = new BadUserService(); // 緊耦合，難以測試
var user = await badUserService.GetUserAsync(1);
Console.WriteLine($"Bad 範例 - 用戶: {user?.Name ?? "找不到用戶"}");

#endregion

#region 第二部分：使用依賴注入解決問題

Console.WriteLine("\n=== 第二部分：使用依賴注入解決問題 ===");

// 設定依賴注入容器
var services = new ServiceCollection();

// 註冊服務到容器中（這是依賴注入的核心）
services.AddTransient<IUserRepository, DatabaseUserRepository>(); // 資料存取層
services.AddTransient<IUserService, UserService>(); // 業務邏輯層
services.AddTransient<IEmailService, EmailService>(); // 外部服務
services.AddLogging(builder => builder.AddConsole()); // 日誌服務

// 建立服務提供者
var serviceProvider = services.BuildServiceProvider();

// 從容器中解析服務（容器會自動處理依賴關係）
var userService = serviceProvider.GetRequiredService<IUserService>();

// 測試依賴注入的效果
var userResult = await userService.GetUserAsync(1);
Console.WriteLine($"DI 範例 - 用戶: {userResult?.Name ?? "找不到用戶"}");

await userService.CreateUserAsync("張三", "zhang.san@example.com");
await userService.NotifyUserAsync(1, "歡迎加入我們的系統！");

#endregion

#region 第三部分：展示不同類型的注入方式

Console.WriteLine("\n=== 第三部分：展示不同類型的注入方式 ===");

// 註冊展示不同注入方式的服務
services.AddTransient<ConstructorInjectionExample>();
services.AddTransient<PropertyInjectionExample>();
services.AddTransient<MethodInjectionExample>();

// 重新建立服務提供者以包含新服務
serviceProvider = services.BuildServiceProvider();

// 1. 構造函數注入範例
var constructorExample = serviceProvider.GetRequiredService<ConstructorInjectionExample>();
constructorExample.DoWork();

// 2. 屬性注入範例（需要手動設定）
var propertyExample = serviceProvider.GetRequiredService<PropertyInjectionExample>();
propertyExample.UserRepository = serviceProvider.GetRequiredService<IUserRepository>();
propertyExample.DoWork();

// 3. 方法注入範例
var methodExample = serviceProvider.GetRequiredService<MethodInjectionExample>();
var repository = serviceProvider.GetRequiredService<IUserRepository>();
methodExample.SetRepository(repository);
methodExample.DoWork();

#endregion

#region 第四部分：服務生命週期展示

Console.WriteLine("\n=== 第四部分：服務生命週期展示 ===");

// 清空並重新配置服務以展示生命週期
services = new ServiceCollection();
services.AddLogging(builder => builder.AddConsole());

// 不同的服務生命週期
services.AddTransient<IUserRepository, DatabaseUserRepository>(); // Transient: 每次請求都建立新實例
services.AddScoped<IScopedService, ScopedService>();               // Scoped: 在同一範圍內使用同一實例
services.AddSingleton<ISingletonService, SingletonService>();     // Singleton: 整個應用程式生命週期中只有一個實例

serviceProvider = services.BuildServiceProvider();

// 展示不同生命週期的效果
using (var scope1 = serviceProvider.CreateScope())
{
    var transient1 = scope1.ServiceProvider.GetRequiredService<IUserRepository>();
    var transient2 = scope1.ServiceProvider.GetRequiredService<IUserRepository>();
    var scoped1 = scope1.ServiceProvider.GetRequiredService<IScopedService>();
    var scoped2 = scope1.ServiceProvider.GetRequiredService<IScopedService>();
    var singleton1 = scope1.ServiceProvider.GetRequiredService<ISingletonService>();
    
    Console.WriteLine($"Scope 1 - Transient 相同實例: {ReferenceEquals(transient1, transient2)}");
    Console.WriteLine($"Scope 1 - Scoped 相同實例: {ReferenceEquals(scoped1, scoped2)}");
    Console.WriteLine($"Scope 1 - Singleton ID: {singleton1.InstanceId}");
}

using (var scope2 = serviceProvider.CreateScope())
{
    var scoped3 = scope2.ServiceProvider.GetRequiredService<IScopedService>();
    var singleton2 = scope2.ServiceProvider.GetRequiredService<ISingletonService>();
    
    Console.WriteLine($"Scope 2 - Singleton ID: {singleton2.InstanceId} (應該與 Scope 1 相同)");
}

#endregion

#region 第五部分：單元測試範例

Console.WriteLine("\n=== 第五部分：展示依賴注入如何讓程式碼可測試 ===");

await DesignPatternApp.Tests.UnitTestExample.RunAllTests();

#endregion

// 清理資源
serviceProvider.Dispose();

#region 模型和介面定義

/// <summary>
/// 用戶實體模型
/// </summary>
public class User(int id, string name, string email)
{
    public int Id { get; } = id;
    public string Name { get; } = name;
    public string Email { get; } = email;
    public DateTime CreatedAt { get; } = DateTime.Now;
}

/// <summary>
/// 用戶資料存取層介面
/// 定義了所有與用戶資料相關的操作
/// 使用介面的好處：解耦、可測試、可替換實作
/// </summary>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(int id);
    Task<IEnumerable<User>> GetAllAsync();
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task DeleteAsync(int id);
}

/// <summary>
/// 用戶業務邏輯服務介面
/// 定義了用戶相關的業務操作
/// </summary>
public interface IUserService
{
    Task<User?> GetUserAsync(int id);
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task CreateUserAsync(string name, string email);
    Task UpdateUserAsync(int id, string name, string email);
    Task DeleteUserAsync(int id);
    Task NotifyUserAsync(int userId, string message);
}

/// <summary>
/// 電子郵件服務介面
/// 處理所有郵件相關的操作
/// </summary>
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

/// <summary>
/// 展示 Scoped 生命週期的服務介面
/// </summary>
public interface IScopedService
{
    string InstanceId { get; }
}

/// <summary>
/// 展示 Singleton 生命週期的服務介面
/// </summary>
public interface ISingletonService
{
    string InstanceId { get; }
}

#endregion

#region 沒有依賴注入的問題範例

/// <summary>
/// 問題範例：沒有使用依賴注入的用戶服務
/// 問題：
/// 1. 緊耦合：直接依賴具體類別而非介面
/// 2. 難以測試：無法輕易替換依賴項進行單元測試
/// 3. 違反開放封閉原則：要更換實作必須修改此類別
/// 4. 違反依賴反轉原則：高層模組依賴低層模組
/// </summary>
public class BadUserService
{
    private readonly BadUserRepository _userRepository;
    
    public BadUserService()
    {
        // 問題：直接創建依賴項，造成緊耦合
        _userRepository = new BadUserRepository();
    }
    
    public async Task<User?> GetUserAsync(int id)
    {
        return await _userRepository.GetByIdAsync(id);
    }
}

/// <summary>
/// 問題範例：沒有實作介面的資料存取層
/// </summary>
public class BadUserRepository
{
    public async Task<User?> GetByIdAsync(int id)
    {
        // 模擬資料庫查詢
        await Task.Delay(100);
        return new User(id, "Bad Example User", "bad@example.com");
    }
}

#endregion

#region 依賴注入解決方案

/// <summary>
/// 資料庫用戶資料存取層實作
/// 實作 IUserRepository 介面，提供資料庫存取功能
/// </summary>
public class DatabaseUserRepository(ILogger<DatabaseUserRepository> logger) : IUserRepository
{
    // 使用 Primary Constructor (C# 12 / .NET 8 新特性)
    private readonly ILogger<DatabaseUserRepository> _logger = logger;
    
    // 模擬資料庫中的用戶資料
    private static readonly List<User> _users = [];
    
    public async Task<User?> GetByIdAsync(int id)
    {
        _logger.LogInformation("正在從資料庫查詢用戶 ID: {UserId}", id);
        
        // 模擬資料庫查詢延遲
        await Task.Delay(100);
        
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user == null)
        {
            // 如果找不到，建立一個預設用戶
            user = new User(id, $"用戶_{id}", $"user{id}@example.com");
        }
        
        return user;
    }
    
    public async Task<IEnumerable<User>> GetAllAsync()
    {
        _logger.LogInformation("正在查詢所有用戶");
        await Task.Delay(50);
        return _users.AsEnumerable();
    }
    
    public async Task AddAsync(User user)
    {
        _logger.LogInformation("正在新增用戶: {UserName}", user.Name);
        await Task.Delay(50);
        _users.Add(user);
    }
    
    public async Task UpdateAsync(User user)
    {
        _logger.LogInformation("正在更新用戶 ID: {UserId}", user.Id);
        await Task.Delay(50);
        
        var existingUser = _users.FirstOrDefault(u => u.Id == user.Id);
        if (existingUser != null)
        {
            _users.Remove(existingUser);
            _users.Add(user);
        }
    }
    
    public async Task DeleteAsync(int id)
    {
        _logger.LogInformation("正在刪除用戶 ID: {UserId}", id);
        await Task.Delay(50);
        
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user != null)
        {
            _users.Remove(user);
        }
    }
}

/// <summary>
/// 用戶業務邏輯服務實作
/// 展示構造函數注入（Constructor Injection）- 最常用且推薦的方式
/// 優點：
/// 1. 確保依賴項在物件創建時就被提供
/// 2. 依賴項是不可變的（readonly）
/// 3. 編譯時就能發現依賴項缺失的問題
/// </summary>
public class UserService(
    IUserRepository userRepository, 
    IEmailService emailService, 
    ILogger<UserService> logger) : IUserService
{
    // 使用 Primary Constructor 和 readonly 欄位確保依賴項的不變性
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IEmailService _emailService = emailService;
    private readonly ILogger<UserService> _logger = logger;
    
    public async Task<User?> GetUserAsync(int id)
    {
        _logger.LogInformation("業務邏輯：正在取得用戶 {UserId}", id);
        
        // 透過注入的依賴項執行操作
        var user = await _userRepository.GetByIdAsync(id);
        
        if (user != null)
        {
            _logger.LogInformation("成功取得用戶：{UserName}", user.Name);
        }
        else
        {
            _logger.LogWarning("找不到用戶 ID: {UserId}", id);
        }
        
        return user;
    }
    
    public async Task<IEnumerable<User>> GetAllUsersAsync()
    {
        _logger.LogInformation("業務邏輯：正在取得所有用戶");
        return await _userRepository.GetAllAsync();
    }
    
    public async Task CreateUserAsync(string name, string email)
    {
        _logger.LogInformation("業務邏輯：正在建立新用戶 {UserName}", name);
        
        // 業務邏輯驗證
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("用戶名稱不能為空", nameof(name));
        
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("電子郵件不能為空", nameof(email));
        
        // 建立新用戶
        var user = new User(Random.Shared.Next(1000, 9999), name, email);
        await _userRepository.AddAsync(user);
        
        // 發送歡迎郵件
        await _emailService.SendEmailAsync(email, "歡迎加入！", $"歡迎 {name} 加入我們的系統！");
        
        _logger.LogInformation("成功建立用戶：{UserName}", name);
    }
    
    public async Task UpdateUserAsync(int id, string name, string email)
    {
        _logger.LogInformation("業務邏輯：正在更新用戶 {UserId}", id);
        
        var existingUser = await _userRepository.GetByIdAsync(id);
        if (existingUser == null)
        {
            throw new InvalidOperationException($"找不到用戶 ID: {id}");
        }
        
        var updatedUser = new User(id, name, email);
        await _userRepository.UpdateAsync(updatedUser);
        
        _logger.LogInformation("成功更新用戶：{UserName}", name);
    }
    
    public async Task DeleteUserAsync(int id)
    {
        _logger.LogInformation("業務邏輯：正在刪除用戶 {UserId}", id);
        await _userRepository.DeleteAsync(id);
        _logger.LogInformation("成功刪除用戶 ID: {UserId}", id);
    }
    
    public async Task NotifyUserAsync(int userId, string message)
    {
        _logger.LogInformation("業務邏輯：正在通知用戶 {UserId}", userId);
        
        var user = await _userRepository.GetByIdAsync(userId);
        if (user != null)
        {
            await _emailService.SendEmailAsync(user.Email, "系統通知", message);
            _logger.LogInformation("成功發送通知給用戶：{UserName}", user.Name);
        }
    }
}

/// <summary>
/// 電子郵件服務實作
/// </summary>
public class EmailService(ILogger<EmailService> logger) : IEmailService
{
    private readonly ILogger<EmailService> _logger = logger;
    
    public async Task SendEmailAsync(string to, string subject, string body)
    {
        _logger.LogInformation("正在發送郵件到: {EmailTo}, 主題: {Subject}", to, subject);
        
        // 模擬發送郵件的延遲
        await Task.Delay(200);
        
        // 在實際應用中，這裡會呼叫 SMTP 服務或第三方郵件服務
        Console.WriteLine($"📧 [模擬郵件] 收件人: {to}, 主題: {subject}, 內容: {body}");
        
        _logger.LogInformation("郵件發送成功");
    }
}

#endregion

#region 不同注入方式的範例

/// <summary>
/// 構造函數注入範例（推薦使用）
/// 優點：依賴項在建立時就確定，確保物件完整性
/// 缺點：如果依賴項過多，構造函數可能變得複雜
/// </summary>
public class ConstructorInjectionExample(IUserRepository userRepository)
{
    private readonly IUserRepository _userRepository = userRepository;
    
    public void DoWork()
    {
        Console.WriteLine("📝 構造函數注入：依賴項在建立物件時注入，確保依賴項不為 null");
        // 使用 _userRepository 進行操作...
    }
}

/// <summary>
/// 屬性注入範例（較少使用）
/// 優點：可選的依賴項，不會讓構造函數過於複雜
/// 缺點：依賴項可能為 null，需要檢查；破壞了封裝性
/// </summary>
public class PropertyInjectionExample
{
    // 屬性注入：透過公開屬性設定依賴項
    public IUserRepository? UserRepository { get; set; }
    
    public void DoWork()
    {
        if (UserRepository == null)
        {
            throw new InvalidOperationException("UserRepository 未設定！屬性注入需要手動設定依賴項。");
        }
        
        Console.WriteLine("📝 屬性注入：依賴項透過屬性設定，需要檢查 null 值");
        // 使用 UserRepository 進行操作...
    }
}

/// <summary>
/// 方法注入範例（很少使用）
/// 優點：可以在執行時動態提供依賴項
/// 缺點：依賴項的生命週期管理複雜，容易出錯
/// </summary>
public class MethodInjectionExample
{
    private IUserRepository? _userRepository;
    
    // 方法注入：透過方法參數提供依賴項
    public void SetRepository(IUserRepository userRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        Console.WriteLine("📝 方法注入：依賴項透過方法參數注入");
    }
    
    public void DoWork()
    {
        if (_userRepository == null)
        {
            throw new InvalidOperationException("Repository 未設定！請先呼叫 SetRepository 方法。");
        }
        
        Console.WriteLine("📝 方法注入：使用透過方法注入的依賴項");
        // 使用 _userRepository 進行操作...
    }
}

#endregion

#region 服務生命週期範例

/// <summary>
/// Scoped 服務範例
/// 在同一個範圍（Scope）內，會使用相同的實例
/// 在 Web 應用程式中，通常一個 HTTP 請求就是一個範圍
/// </summary>
public class ScopedService : IScopedService
{
    public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..8];
    
    public ScopedService()
    {
        Console.WriteLine($"🔄 建立 ScopedService 實例: {InstanceId}");
    }
}

/// <summary>
/// Singleton 服務範例
/// 在整個應用程式生命週期中，只會建立一個實例
/// 適用於無狀態的服務，如設定、快取等
/// </summary>
public class SingletonService : ISingletonService
{
    public string InstanceId { get; } = Guid.NewGuid().ToString("N")[..8];
    
    public SingletonService()
    {
        Console.WriteLine($"⭐ 建立 SingletonService 實例: {InstanceId}");
    }
}

#endregion
