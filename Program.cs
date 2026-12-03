using aznews.Helpers;
using aznews.Models;
using aznews.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.SemanticKernel;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddControllersWithViews();

// Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".aznews.session";
});

// ===== TH12: VnPay =====
builder.Services.Configure<VnPayOptions>(builder.Configuration.GetSection("VnPay"
));
builder.Services.AddScoped<VnPayService>();
builder.Services.AddScoped<PaymentResultService>();
builder.Services.AddHostedService<PendingPaymentCleanupService>();

// ===== TH13: Chatbot =====
#pragma warning disable SKEXP0010
builder.Services.AddTransient<Kernel>(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    string modelId = cfg["AI:ModelId"] ?? throw new InvalidOperationException("Thiếu AI:ModelId");
    string apiKey = cfg["AI:ApiKey"] ?? throw new InvalidOperationException("Thiếu AI:ApiKey (User Secrets)");
    string endpoint = cfg["AI:Endpoint"] ?? "";
    var kb = Kernel.CreateBuilder();
    if (string.IsNullOrWhiteSpace(endpoint))
        kb.AddOpenAIChatCompletion(modelId: modelId, apiKey: apiKey);
    else
        kb.AddOpenAIChatCompletion(modelId: modelId, endpoint: new Uri(endpoint), apiKey: apiKey);
    return kb.Build();
});
#pragma warning restore SKEXP0010

builder.Services.Configure<aznews.Services.RagOptions>(builder.Configuration.GetSection("Rag"));
builder.Services.AddHttpClient<aznews.Services.EmbeddingClient>();
builder.Services.AddScoped<aznews.Services.PostIndexer>();
builder.Services.AddScoped<aznews.Services.PostRetriever>();
builder.Services.AddScoped<aznews.Services.RagChatService>(); 

// Thêm vào Program.cs, ngay dưới phần đăng ký của TH13 (trước var app = builder.Build();)
// ===== TH14: Function Calling & Hybrid Agent =====
builder.Services.AddScoped<aznews.Plugins.ShopPlugin>();
builder.Services.AddScoped<aznews.Plugins.OrderPlugin>();
builder.Services.AddScoped<aznews.Plugins.ArticlePlugin>();
builder.Services.AddScoped<aznews.Services.AgentChatService>();

// appsettings.json (mô hình phải hỗ trợ Tool Use):
// "AI": {
//   "ModelId": "llama-3.3-70b-versatile",
//   "Endpoint": "https://api.groq.com/openai/v1"
// }


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// wwwroot
app.UseStaticFiles();

// Thư mục uploads (chỉ thêm nếu thư mục tồn tại, tránh crash)
var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
Directory.CreateDirectory(uploadsPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsPath),
    RequestPath = "/files"
});

app.UseRouting();

app.UseSession();        // <-- QUAN TRỌNG: sau UseRouting, trước MapControllerRoute

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

//Admin/post-index1.html
//Admin/file-manager
//Admin/Post/Create
//http://localhost:5048/Admin/payment-index1.html