# DemoApi

基于 **ASP.NET Core (.NET 10)** 的后端 API 项目，内置完整的认证授权、用户管理、操作日志审计与通用 CRUD 框架，可直接作为新项目的脚手架使用。

## 功能特性

- **JWT 认证**：注册、登录、访问令牌 + 刷新令牌双令牌机制、修改密码、退出登录（会话吊销）
- **基于角色的授权**：全局默认要求登录，管理员接口显式标注 `Roles = Admin`；匿名接口（登录/注册/刷新）显式标注 `[AllowAnonymous]`
- **通用 CRUD 框架**：`BaseController` 提供分页查询、详情、新增、修改、删除、批量新增、批量删除、软删除恢复等标准接口，新增业务模块只需继承即可
- **操作日志审计**：EF Core `SaveChanges` 拦截自动记录"谁在什么时候对哪条数据做了什么"（含变更前后值），支持分页筛选查询
- **软删除**：数据默认逻辑删除，提供恢复接口
- **并发控制**：实体版本号（rowversion 风格）乐观锁，防止并发覆盖
- **接口限流**：登录/注册/刷新接口独立限流策略，防止暴力破解
- **统一响应与异常**：`ApiResponse<T>` 统一返回格式；全局异常过滤器统一错误输出；每个响应附带 `traceId` 便于排查
- **健康检查**：`/health` 端点含数据库连通性探测，无需登录
- **结构化日志**：Serilog 输出到控制台 + 按天滚动文件（保留 7 天），每个请求记录方法/路径/状态码/耗时
- **管理员种子**：启动时幂等初始化默认管理员账号，可通过配置关闭

## 技术栈

| 组件 | 说明 |
| --- | --- |
| .NET 10 / ASP.NET Core | Web 框架 |
| Entity Framework Core 9 + Pomelo | ORM，MySQL 驱动（启用失败重试） |
| Swashbuckle (Swagger) | 接口文档，按模块拆分（auth / users / logs） |
| Serilog | 结构化日志 |
| Mapster | DTO ↔ 实体对象映射 |
| xUnit + WebApplicationFactory | 集成测试（真实 MySQL 测试库） |

## 项目结构

```text
DemoApi/
├── Program.cs                 # 应用入口：服务注册、中间件管线、启动迁移与种子
├── AppDbContext.cs            # EF Core 上下文：自动注册实体、审计字段、操作日志拦截
├── AppDbContextFactory.cs     # 设计时迁移工厂（dotnet ef 使用）
├── Controllers/
│   ├── BaseController.cs      # 通用 CRUD 控制器（分页/增删改/批量/恢复）
│   ├── AuthController.cs      # 认证接口（register/login/refresh/...）
│   ├── UsersController.cs     # 用户管理（仅管理员）+ 角色设置/密码重置
│   └── OperationLogsController.cs  # 操作日志查询（仅管理员）
├── Services/                  # 业务服务接口与实现（IAuthService、IUserService、IUnitOfWork 等）
├── Models/
│   ├── Entity/                # 数据库实体（继承 BaseEntity）
│   ├── DTO/                   # 请求入参
│   ├── VO/                    # 响应出参
│   ├── Common/                # ApiResponse、异常、Roles 常量等
│   └── Mapping/               # Mapster 映射配置
├── Options/                   # 强类型配置绑定（JwtOptions）
├── Extensions/                # 服务注册扩展（认证、限流、CORS、种子）
├── Filters/                   # 全局异常过滤器、TraceId 结果过滤器
├── Migrations/                # EF Core 数据库迁移
├── DemoApi.Tests/             # 集成测试（xUnit + TestServer + 独立测试库 demoapi_tests）
├── appsettings.json           # 通用配置（敏感值留空）
└── appsettings.Development.json
```

## 快速开始

### 环境要求

- .NET 10 SDK
- MySQL 8.0+（需提前建好数据库，如 `CREATE DATABASE demo_api DEFAULT CHARACTER SET utf8mb4;`）

### 1. 配置敏感信息

连接字符串和 JWT 密钥**不提交到代码仓库**：`appsettings.json` 中对应字段留空，开发环境通过 user-secrets 注入（项目已配置 `UserSecretsId`）：

```bash
# 在项目根目录（DemoApi.csproj 所在目录）执行
dotnet user-secrets set "ConnectionStrings:MySQLConnection1" "Server=localhost;Port=3306;Database=demo_api;User=root;Password=你的密码;"

# JWT 签名密钥：至少 32 个字符，建议使用随机字符串（如 openssl rand -base64 48 的输出）
dotnet user-secrets set "Jwt:SecretKey" "一段至少32个字符的随机密钥字符串"
```

两项未配置时启动会抛出明确的 `InvalidOperationException` 提示。

### 2. 运行

```bash
dotnet run
```

- 开发环境默认 `Database:Migrate = true`，启动时自动应用全部迁移并初始化管理员
- Swagger 文档地址会在启动时打印到控制台，通常为 `https://localhost:<port>/swagger`

### 3. 默认管理员

首次启动会根据 `AdminSeed` 配置创建管理员（幂等，已存在则跳过）：

| 用户名 | 密码 |
| --- | --- |
| `admin` | `Admin@123456` |

> 生产环境务必修改 `AdminSeed:Password` 或设置 `AdminSeed:Enabled = false` 后手工建号。

## 配置说明（appsettings.json）

| 配置项 | 默认值 | 说明 |
| --- | --- | --- |
| `ConnectionStrings:MySQLConnection1` | 空 | MySQL 连接字符串（user-secrets / 环境变量注入） |
| `Jwt:Issuer` / `Jwt:Audience` | `DemoApi` / `DemoApiClient` | 令牌签发者与受众 |
| `Jwt:SecretKey` | 空 | 签名密钥，≥ 32 字符（user-secrets / 环境变量注入） |
| `Jwt:AccessTokenMinutes` | `30` | 访问令牌有效期 |
| `Jwt:RefreshTokenDays` | `7` | 刷新令牌有效期 |
| `Database:Migrate` | `false` | 启动时是否自动执行 `Database.MigrateAsync()`（开发环境为 `true`） |
| `Auth:AllowRegister` | `true` | 是否开放自助注册，关闭后由管理员创建账号 |
| `Cors:AllowedOrigins` | `[]` | 允许的跨域来源列表 |
| `RateLimiting:Auth:PermitLimit` / `WindowSeconds` | `10` / `60` | 认证接口限流：60 秒内最多 10 次 |
| `AdminSeed:Enabled` / `UserName` / `Password` | `true` / `admin` / `Admin@123456` | 启动时初始化管理员 |
| `Serilog` | — | 日志级别、输出目标（控制台 + 按天滚动文件） |

生产环境用环境变量覆盖敏感配置，层级用双下划线分隔，例如：

```bash
ConnectionStrings__MySQLConnection1="..."
Jwt__SecretKey="..."
```

## API 概览

所有响应均为统一格式：

```json
{ "code": 200, "message": "ok", "data": { }, "traceId": "..." }
```

### 认证模块 `api/auth`（Swagger 分组 auth）

| 方法 | 路径 | 鉴权 | 说明 |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | 匿名（限流） | 注册并直接返回令牌，固定普通角色 |
| POST | `/api/auth/login` | 匿名（限流） | 登录，返回 accessToken / refreshToken |
| POST | `/api/auth/refresh` | 匿名（限流） | 用 refreshToken 换新令牌 |
| POST | `/api/auth/change-password` | 登录 | 修改自己的密码 |
| POST | `/api/auth/logout` | 登录 | 吊销当前刷新令牌会话 |
| GET | `/api/auth/me` | 登录 | 当前登录用户信息 |

### 用户模块 `api/users`（Swagger 分组 users，仅管理员）

继承 `BaseController` 的标准 CRUD：

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/api/users` | 分页查询（支持筛选） |
| GET | `/api/users/{id}` | 详情 |
| POST | `/api/users` | 新增 |
| PUT | `/api/users/{id}` | 修改 |
| DELETE | `/api/users/{id}` | 删除（软删除） |
| POST | `/api/users/batch` | 批量新增 |
| DELETE | `/api/users/batch` | 批量删除 |
| POST | `/api/users/{id}/restore` | 恢复软删除数据 |
| PUT | `/api/users/{id}/role` | 设置角色（Admin / User），不允许降级最后一个管理员 |
| PUT | `/api/users/{id}/password` | 重置密码，重置后该用户需重新登录 |

### 操作日志 `api/operationlogs`（Swagger 分组 logs，仅管理员）

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| GET | `/api/operationlogs` | 分页查询，支持按实体、操作人、动作、时间范围筛选 |

### 其他

| 方法 | 路径 | 鉴权 | 说明 |
| --- | --- | --- | --- |
| GET | `/health` | 匿名 | 健康检查（含数据库连通性） |

## Swagger 调试

开发环境下访问 `/swagger`，文档按模块拆分为三个页面。点击右上角 **Authorize**，填入登录接口返回的 `accessToken`（无需手动加 `Bearer ` 前缀），即可调试受保护接口；授权信息持久化在浏览器本地存储中。

## 运行测试

集成测试使用独立的 `demoapi_tests` 测试库，每次运行前自动删除重建并应用全部迁移（不触碰开发库），连接串复用主项目的 user-secrets：

```bash
dotnet test
```

## 日常开发

### 新增一个业务模块

1. 在 `Models/Entity` 下新建实体，继承 `BaseEntity`（自动获得主键、审计字段、软删除、版本号，无需手动注册 DbSet）
2. 在 `AppDbContext.OnModelCreating` 中按需配置表名列名与索引
3. 创建 `XxxDto` / `XxxVO` 并在 `Models/Mapping` 配置 Mapster 映射
4. 实现 `IXxxService : IBaseService<...>` 并注册服务
5. 新建控制器继承 `BaseController<IXxxService, ...>`，标注 `[ApiExplorerSettings(GroupName = "...")]`
6. 在 `Program.cs` 的 Swagger 多文档配置中登记该分组
7. `dotnet ef migrations add Xxx` 生成迁移

### 数据库迁移

```bash
dotnet ef migrations add 描述文字     # 生成迁移
dotnet ef database update            # 手动应用（或依赖启动时自动迁移）
dotnet ef migrations list            # 查看迁移列表
```

## 日志

- 控制台输出 + `logs/log-YYYYMMDD.txt` 按天滚动，保留最近 7 天
- 每个请求输出一条结构化日志（方法、路径、状态码、耗时、RequestId）
- 响应头与 `ApiResponse.traceId` 可用于跨日志定位单次请求

## 安全注意事项

- 敏感配置一律走 user-secrets / 环境变量，不要提交到 `appsettings.json`
- 生产环境请更换默认管理员密码与 JWT 密钥
- 登录、注册、刷新接口已配置限流，可按需调整 `RateLimiting` 配置
