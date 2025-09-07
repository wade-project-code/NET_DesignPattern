# 依賴注入 (Dependency Injection) 設計模式完整範例解說

本範例展示了 .NET 8 中依賴注入設計模式的完整實作，包含以下重點：

1. 問題識別：沒有依賴注入的問題
2. 解決方案：使用依賴注入解決問題  
3. 三種注入方式：構造函數、屬性、方法注入
4. 服務生命週期：Transient、Scoped、Singleton
5. 單元測試：展示依賴注入如何讓程式碼可測試

## 一、依賴注入的核心概念

依賴注入是一種實現控制反轉 (IoC) 的設計模式，其核心思想是：
- 高層模組不應該依賴低層模組，兩者都應該依賴於抽象
- 抽象不應該依賴於具體實作，具體實作應該依賴於抽象

## 二、沒有依賴注入時的問題

參見 BadUserService 類別：
- 緊耦合：直接創建依賴項 (new BadUserRepository())
- 難以測試：無法模擬依賴項
- 違反開放封閉原則：要更換實作必須修改類別
- 違反依賴反轉原則：高層模組依賴低層模組

## 三、依賴注入的解決方案

1. 定義介面 (IUserRepository, IUserService, IEmailService)
2. 實作介面 (DatabaseUserRepository, UserService, EmailService)
3. 註冊服務到 DI 容器
4. 透過容器解析依賴關係

## 四、三種注入方式比較

### 1. 構造函數注入 (Constructor Injection) - 推薦使用
   **優點：**
   - 依賴項在建立時就確定，確保物件完整性
   - 依賴項是不可變的 (readonly)
   - 編譯時就能發現依賴項缺失的問題
   - 強制提供所有必要的依賴項
   
   **缺點：**
   - 如果依賴項過多，構造函數可能變得複雜
   
   **範例：**UserService 類別使用 Primary Constructor

### 2. 屬性注入 (Property Injection) - 較少使用
   **優點：**
   - 可選的依賴項，不會讓構造函數過於複雜
   - 支援循環依賴的情況
   
   **缺點：**
   - 依賴項可能為 null，需要檢查
   - 破壞了封裝性
   - 無法確保依賴項在使用前被設定
   
   **範例：**PropertyInjectionExample 類別

### 3. 方法注入 (Method Injection) - 很少使用
   **優點：**
   - 可以在執行時動態提供依賴項
   - 適用於特定方法需要特定依賴項的情況
   
   **缺點：**
   - 依賴項的生命週期管理複雜
   - 容易忘記呼叫注入方法
   - 程式碼複雜度增加
   
   **範例：**MethodInjectionExample 類別

## 五、服務生命週期

.NET 8 內建 DI 容器支援三種服務生命週期：

### 1. Transient (短暫的)
   - 每次請求都建立新實例
   - 適用於輕量級、無狀態的服務
   - 使用：`services.AddTransient<IService, Service>()`

### 2. Scoped (範圍的)
   - 在同一範圍內使用相同實例
   - 在 Web 應用程式中，通常一個 HTTP 請求就是一個範圍
   - 適用於需要在同一請求中保持狀態的服務
   - 使用：`services.AddScoped<IService, Service>()`

### 3. Singleton (單例的)
   - 整個應用程式生命週期中只有一個實例
   - 適用於無狀態、線程安全的服務，如設定、快取等
   - 使用：`services.AddSingleton<IService, Service>()`

## 六、.NET 8 新特性應用

本範例使用了多項 .NET 8 / C# 12 新特性：

### 1. Primary Constructor (主要構造函數)
   - User 類別：`public class User(int id, string name, string email)`
   - UserService 類別：`public class UserService(IUserRepository userRepository, ...)`
   
### 2. Collection Expressions (集合表達式)
   - `private static readonly List<User> _users = [];`
   
### 3. String Interpolation 改進
   - 結構化日誌：`_logger.LogInformation("正在查詢用戶 {UserId}", id)`
   
### 4. Pattern Matching 改進
   - Record 類別：`public record EmailRecord(string To, string Subject, string Body)`

## 七、單元測試的優勢

依賴注入讓單元測試變得容易：

1. **隔離測試：**透過 Mock 物件隔離被測試的類別
2. **可預測性：**Mock 物件提供可預測的回傳值
3. **驗證互動：**可以驗證依賴項是否被正確呼叫
4. **快速執行：**不依賴外部資源 (資料庫、網路等)

範例中的 MockUserRepository 和 MockEmailService 展示了如何建立 Mock 物件。

## 八、最佳實務建議

### 1. 介面設計原則：
   - 介面應該小而專注 (Interface Segregation Principle)
   - 定義清晰的契約
   - 避免過於複雜的介面

### 2. 依賴項管理：
   - 優先使用構造函數注入
   - 避免依賴項過多 (建議不超過 5-6 個)
   - 使用介面而非具體類別

### 3. 生命週期選擇：
   - 預設使用 Transient，除非有特殊需求
   - Scoped 適用於 Web 應用程式的請求範圍
   - Singleton 需要考慮線程安全性

### 4. 測試策略：
   - 為每個公開方法建立單元測試
   - 使用 Mock 物件模擬依賴項
   - 測試正常情況和異常情況

## 九、常見陷阱和注意事項

### 1. 循環依賴：
   - A 依賴 B，B 又依賴 A
   - **解決方案：**重新設計介面，引入中介者模式

### 2. 過度注入：
   - 不是所有依賴都需要注入
   - 簡單的值物件或工具類別不需要注入

### 3. 生命週期陷阱：
   - Singleton 服務不能依賴 Scoped 或 Transient 服務
   - 可能造成記憶體洩漏

### 4. 效能考慮：
   - DI 容器有輕微的效能開銷
   - 在高效能情境下需要考慮這點

## 十、進階主題

1. 裝飾器模式與 DI 結合
2. 泛型服務註冊
3. 條件式註冊
4. 多重實作處理
5. 自定義服務提供者

這些主題在實際專案中會遇到，建議深入研究。

---

## 總結

依賴注入是現代 .NET 開發的基石，掌握其原理和應用對於建立可維護、可測試、可擴展的應用程式至關重要。本範例提供了完整的學習路徑，從基礎概念到實際應用，幫助您深入理解依賴注入模式。

## 檔案結構

- `Program.cs` - 主程式展示問題場景和完整解決方案
- `UnitTestExample.cs` - 單元測試範例展示可測試性
- `README.md` - 本說明文件