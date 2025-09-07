using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace DesignPatternApp.Tests
{
    /// <summary>
    /// 展示依賴注入如何讓程式碼變得可測試
    /// 這個範例展示了如何為使用依賴注入的類別建立單元測試
    /// </summary>
    public class UnitTestExample
    {
        /// <summary>
        /// 測試用戶服務的取得用戶功能
        /// 透過 Mock 物件來隔離被測試的類別
        /// </summary>
        public static async Task TestUserService_GetUser_Success()
        {
            Console.WriteLine("\n=== 單元測試範例：測試用戶服務 ===");
            
            // Arrange: 設定測試環境
            var mockUserRepository = new MockUserRepository();
            var mockEmailService = new MockEmailService();
            var mockLogger = new MockLogger<UserService>();
            
            // 使用 Mock 物件建立被測試的服務
            var userService = new UserService(mockUserRepository, mockEmailService, mockLogger);
            
            // Act: 執行被測試的方法
            var result = await userService.GetUserAsync(999);
            
            // Assert: 驗證結果
            if (result != null && result.Name == "測試用戶_999")
            {
                Console.WriteLine("測試通過：成功取得用戶");
                Console.WriteLine($"用戶資訊：{result.Name} ({result.Email})");
            }
            else
            {
                Console.WriteLine("測試失敗：無法取得預期的用戶資料");
            }
            
            // 驗證依賴項是否被正確呼叫
            if (mockUserRepository.WasCalled)
            {
                Console.WriteLine("驗證通過：Repository 方法被正確呼叫");
            }
            else
            {
                Console.WriteLine("驗證失敗：Repository 方法未被呼叫");
            }
        }
        
        /// <summary>
        /// 測試建立用戶功能，包含業務邏輯驗證
        /// </summary>
        public static async Task TestUserService_CreateUser_WithValidation()
        {
            Console.WriteLine("\n=== 單元測試範例：測試建立用戶驗證 ===");
            
            // Arrange
            var mockUserRepository = new MockUserRepository();
            var mockEmailService = new MockEmailService();
            var mockLogger = new MockLogger<UserService>();
            
            var userService = new UserService(mockUserRepository, mockEmailService, mockLogger);
            
            try
            {
                // Act: 測試空名稱的情況
                await userService.CreateUserAsync("", "test@example.com");
                Console.WriteLine("測試失敗：應該拋出參數異常");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"測試通過：正確拋出參數異常 - {ex.Message}");
            }
            
            try
            {
                // Act: 測試有效的用戶建立
                await userService.CreateUserAsync("測試用戶", "test@example.com");
                Console.WriteLine("測試通過：成功建立有效用戶");
                
                // 驗證郵件是否被發送
                if (mockEmailService.EmailsSent.Count > 0)
                {
                    var email = mockEmailService.EmailsSent.First();
                    Console.WriteLine($"驗證通過：歡迎郵件已發送至 {email.To}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"測試失敗：建立用戶時發生異常 - {ex.Message}");
            }
        }
        
        /// <summary>
        /// 執行所有測試
        /// </summary>
        public static async Task RunAllTests()
        {
            await TestUserService_GetUser_Success();
            await TestUserService_CreateUser_WithValidation();
        }
    }
    
    #region Mock 物件實作
    
    /// <summary>
    /// Mock 用戶 Repository
    /// 在測試中模擬資料庫操作，避免依賴真實的資料庫
    /// </summary>
    public class MockUserRepository : IUserRepository
    {
        private readonly List<User> _users = [];
        public bool WasCalled { get; private set; } = false;
        
        public async Task<User?> GetByIdAsync(int id)
        {
            WasCalled = true;
            await Task.Delay(1); // 模擬非同步操作
            
            // 回傳可預測的測試資料
            return new User(id, $"測試用戶_{id}", $"test{id}@example.com");
        }
        
        public async Task<IEnumerable<User>> GetAllAsync()
        {
            WasCalled = true;
            await Task.Delay(1);
            return _users.AsEnumerable();
        }
        
        public async Task AddAsync(User user)
        {
            WasCalled = true;
            await Task.Delay(1);
            _users.Add(user);
        }
        
        public async Task UpdateAsync(User user)
        {
            WasCalled = true;
            await Task.Delay(1);
            var existing = _users.FirstOrDefault(u => u.Id == user.Id);
            if (existing != null)
            {
                _users.Remove(existing);
                _users.Add(user);
            }
        }
        
        public async Task DeleteAsync(int id)
        {
            WasCalled = true;
            await Task.Delay(1);
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user != null)
            {
                _users.Remove(user);
            }
        }
    }
    
    /// <summary>
    /// Mock 郵件服務
    /// 在測試中記錄郵件發送情況，而不實際發送郵件
    /// </summary>
    public class MockEmailService : IEmailService
    {
        public List<EmailRecord> EmailsSent { get; } = [];
        
        public async Task SendEmailAsync(string to, string subject, string body)
        {
            await Task.Delay(1); // 模擬非同步操作
            
            EmailsSent.Add(new EmailRecord(to, subject, body));
            Console.WriteLine($"[Mock] 記錄郵件：{to} - {subject}");
        }
    }
    
    /// <summary>
    /// 郵件記錄類別，用於測試驗證
    /// </summary>
    public record EmailRecord(string To, string Subject, string Body);
    
    /// <summary>
    /// Mock Logger
    /// 在測試中模擬日誌記錄功能
    /// </summary>
    public class MockLogger<T> : ILogger<T>
    {
        public List<string> LogEntries { get; } = [];
        
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            => null;
        
        public bool IsEnabled(LogLevel logLevel) => true;
        
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            var message = formatter(state, exception);
            LogEntries.Add($"[{logLevel}] {message}");
            
            // 在測試中可以選擇是否顯示日誌
            // Console.WriteLine($"[Mock Logger] {message}");
        }
    }
    
    #endregion
}