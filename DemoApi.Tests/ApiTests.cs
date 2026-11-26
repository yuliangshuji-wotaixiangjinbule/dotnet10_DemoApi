using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using Xunit;

namespace DemoApi.Tests;

/// <summary>
/// CRUD 框架核心链路集成测试（真实 MySQL 测试库 + TestServer）
/// </summary>
public class ApiTests : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly ApiFactory _factory;

    public ApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // ----------  helpers ----------

    private static string UniqueUserName() => "t" + Guid.NewGuid().ToString("N")[..12];

    private HttpClient CreateClient(string? token = null)
    {
        var client = _factory.CreateClient();
        if (token is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        return client;
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<ApiResponse<T>>(Json))!;

    private async Task<TokenVO> RegisterAsync(string userName, string password = "Test@123456")
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new UserCreateDto
        {
            UserName = userName,
            Name = "集成测试",
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadAsync<TokenVO>(response)).Data!;
    }

    private async Task<TokenVO> LoginAsync(string userName, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginDto { UserName = userName, Password = password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await ReadAsync<TokenVO>(response)).Data!;
    }

    private async Task<string> AdminTokenAsync()
        => (await LoginAsync(ApiFactory.AdminUserName, ApiFactory.AdminPassword)).AccessToken;

    private static UserCreateDto NewUserDto(string userName) => new()
    {
        UserName = userName,
        Name = "集成测试",
        Password = "Test@123456"
    };

    // ----------  认证与权限 ----------

    [Fact]
    public async Task Register_Then_Me_Returns_NormalRole()
    {
        var userName = UniqueUserName();
        var token = await RegisterAsync(userName);

        var me = await ReadAsync<UserVO>(await CreateClient(token.AccessToken).GetAsync("/api/auth/me"));

        Assert.True(me.Success);
        Assert.Equal(userName, me.Data!.UserName);
        Assert.Equal(Roles.User, me.Data.Role);
        Assert.False(string.IsNullOrEmpty(me.TraceId));
    }

    [Fact]
    public async Task Protected_Endpoint_Without_Token_Returns_401()
    {
        var response = await CreateClient().GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await ReadAsync<object>(response);
        Assert.Equal(401, body.Code);
        Assert.False(string.IsNullOrEmpty(body.TraceId));
    }

    [Fact]
    public async Task Normal_User_Cannot_Manage_Users()
    {
        var token = await RegisterAsync(UniqueUserName());

        var response = await CreateClient(token.AccessToken).GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Last_Admin_Cannot_Be_Demoted()
    {
        var adminToken = await AdminTokenAsync();
        var client = CreateClient(adminToken);
        var me = (await ReadAsync<UserVO>(await client.GetAsync("/api/auth/me"))).Data!;

        var response = await client.PutAsJsonAsync($"/api/users/{me.Id}/role", new SetUserRoleDto { Role = Roles.User });

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    // ----------  CRUD / 并发 / 恢复 ----------

    [Fact]
    public async Task Admin_Crud_Flow_With_Version_And_Restore()
    {
        var client = CreateClient(await AdminTokenAsync());
        var userName = UniqueUserName();

        // 新增
        var created = (await ReadAsync<UserVO>(await client.PostAsJsonAsync("/api/users", NewUserDto(userName)))).Data!;
        Assert.Equal(Roles.User, created.Role);

        // 详情
        var fetched = (await ReadAsync<UserVO>(await client.GetAsync($"/api/users/{created.Id}"))).Data!;
        Assert.Equal(userName, fetched.UserName);

        // 更新（带正确版本号 → 版本自增）
        var update = new UserUpdateDto { UserName = userName, Name = "改名测试", Version = fetched.Version };
        var updated = (await ReadAsync<UserVO>(await client.PutAsJsonAsync($"/api/users/{created.Id}", update))).Data!;
        Assert.Equal("改名测试", updated.Name);
        Assert.Equal(fetched.Version + 1, updated.Version);

        // 软删除后查询 404
        Assert.Equal(HttpStatusCode.OK, (await client.DeleteAsync($"/api/users/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/users/{created.Id}")).StatusCode);

        // 恢复后可查
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync($"/api/users/{created.Id}/restore", null)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/users/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Update_With_Stale_Version_Returns_409()
    {
        var client = CreateClient(await AdminTokenAsync());
        var userName = UniqueUserName();
        var created = (await ReadAsync<UserVO>(await client.PostAsJsonAsync("/api/users", NewUserDto(userName)))).Data!;

        var stale = new UserUpdateDto { UserName = userName, Name = "并发冲突", Version = created.Version + 999 };
        var response = await client.PutAsJsonAsync($"/api/users/{created.Id}", stale);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Duplicate_UserName_Returns_422()
    {
        var client = CreateClient(await AdminTokenAsync());
        var userName = UniqueUserName();
        await client.PostAsJsonAsync("/api/users", NewUserDto(userName));

        var response = await client.PostAsJsonAsync("/api/users", NewUserDto(userName));

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    // ----------  排序 / 批量 ----------

    [Fact]
    public async Task Paged_Sorting_Whitelist_Works()
    {
        var client = CreateClient(await AdminTokenAsync());

        var ok = await client.GetAsync("/api/users?pageIndex=1&pageSize=5&sortField=userName&sortOrder=asc");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var paged = (await ReadAsync<PagedResult<UserVO>>(ok)).Data!;
        Assert.True(paged.Total >= 1);

        // 白名单外字段 → 400
        var bad = await client.GetAsync("/api/users?sortField=passwordHash");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
    }

    [Fact]
    public async Task Batch_Create_Delete_And_Restore()
    {
        var client = CreateClient(await AdminTokenAsync());
        var dtos = Enumerable.Range(0, 3).Select(_ => NewUserDto(UniqueUserName())).ToList();

        // 批量新增
        var createResponse = await client.PostAsJsonAsync("/api/users/batch", dtos);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var items = (await ReadAsync<IReadOnlyList<UserVO>>(createResponse)).Data!;
        Assert.Equal(3, items.Count);

        // 批量删除
        var ids = items.Select(u => u.Id).ToList();
        var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, "/api/users/batch")
        {
            Content = JsonContent.Create(ids)
        };
        var deleteResponse = await client.SendAsync(deleteRequest);
        Assert.Equal(HttpStatusCode.OK, deleteResponse.StatusCode);
        Assert.Equal(3, (await ReadAsync<int>(deleteResponse)).Data);

        // 恢复其中一条
        var restore = await client.PostAsync($"/api/users/{ids[0]}/restore", null);
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
    }

    // ----------  密码 / 令牌 ----------

    [Fact]
    public async Task ChangePassword_Invalidates_Old_Password()
    {
        var userName = UniqueUserName();
        var token = await RegisterAsync(userName);

        var response = await CreateClient(token.AccessToken).PostAsJsonAsync("/api/auth/change-password",
            new ChangePasswordDto { OldPassword = "Test@123456", NewPassword = "New@123456" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // 新密码可登录
        await LoginAsync(userName, "New@123456");

        // 旧密码被拒绝
        var oldLogin = await CreateClient().PostAsJsonAsync("/api/auth/login",
            new LoginDto { UserName = userName, Password = "Test@123456" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
    }

    [Fact]
    public async Task Refresh_Rotation_And_Replay_Detection()
    {
        var userName = UniqueUserName();
        var first = await RegisterAsync(userName);
        var client = CreateClient();

        // 轮换成功
        var rotateResponse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto { RefreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, rotateResponse.StatusCode);
        var rotated = (await ReadAsync<TokenVO>(rotateResponse)).Data!;
        Assert.NotEqual(first.RefreshToken, rotated.RefreshToken);

        // 旧令牌重放 → 401 并吊销全部会话
        var replay = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto { RefreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        // 被连带吊销的新令牌也失效
        var afterReplay = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto { RefreshToken = rotated.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, afterReplay.StatusCode);
    }

    [Fact]
    public async Task Logout_Only_Revokes_Current_Session()
    {
        var userName = UniqueUserName();
        await RegisterAsync(userName);
        var deviceA = await LoginAsync(userName, "Test@123456");
        var deviceB = await LoginAsync(userName, "Test@123456");

        // 设备 A 退出
        var logout = await CreateClient(deviceA.AccessToken).PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);

        var client = CreateClient();

        // A 的刷新令牌失效（退出吊销，不触发重放连带）
        var refreshA = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto { RefreshToken = deviceA.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refreshA.StatusCode);

        // B 不受影响
        var refreshB = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenDto { RefreshToken = deviceB.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, refreshB.StatusCode);
    }

    // ----------  操作日志 ----------

    [Fact]
    public async Task OperationLog_Records_Update_With_Old_And_New_Values()
    {
        var client = CreateClient(await AdminTokenAsync());
        var userName = UniqueUserName();
        var created = (await ReadAsync<UserVO>(await client.PostAsJsonAsync("/api/users", NewUserDto(userName)))).Data!;

        var update = new UserUpdateDto { UserName = userName, Name = "日志改名", Version = created.Version };
        await client.PutAsJsonAsync($"/api/users/{created.Id}", update);

        var logsResponse = await client.GetAsync($"/api/operationlogs?entityType=User&entityId={created.Id}&pageSize=50");
        Assert.Equal(HttpStatusCode.OK, logsResponse.StatusCode);
        var logs = (await ReadAsync<PagedResult<OperationLogVO>>(logsResponse)).Data!;

        // 新增与更新各有一条日志
        Assert.Contains(logs.Items, l => l.Action == "Create");
        var updateLog = Assert.Single(logs.Items, l => l.Action == "Update");

        // 更新日志包含字段级前后值
        Assert.NotNull(updateLog.Changes);
        Assert.Contains("\"Name\"", updateLog.Changes);
        Assert.Contains("日志改名", updateLog.Changes);
        Assert.Contains("old", updateLog.Changes);
        Assert.Contains("new", updateLog.Changes);

        // 操作人是管理员
        Assert.Equal(ApiFactory.AdminUserName, updateLog.UserName);
    }

    [Fact]
    public async Task OperationLog_Delete_Restore_Actions_And_Password_Masked()
    {
        var client = CreateClient(await AdminTokenAsync());
        var userName = UniqueUserName();
        var created = (await ReadAsync<UserVO>(await client.PostAsJsonAsync("/api/users", NewUserDto(userName)))).Data!;

        await client.DeleteAsync($"/api/users/{created.Id}");
        await client.PostAsync($"/api/users/{created.Id}/restore", null);

        var logs = (await ReadAsync<PagedResult<OperationLogVO>>(
            await client.GetAsync($"/api/operationlogs?entityType=User&entityId={created.Id}&pageSize=50"))).Data!;

        Assert.Contains(logs.Items, l => l.Action == "Delete");
        Assert.Contains(logs.Items, l => l.Action == "Restore");

        // 新增日志中的密码哈希已脱敏，不落真实值
        var createLog = Assert.Single(logs.Items, l => l.Action == "Create");
        Assert.Contains("[REDACTED]", createLog.Changes);
        Assert.DoesNotContain("PasswordHash\":\"AQ", createLog.Changes);

        // 普通用户无权查看操作日志
        var normalToken = await RegisterAsync(UniqueUserName());
        var forbidden = await CreateClient(normalToken.AccessToken).GetAsync("/api/operationlogs");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }
}