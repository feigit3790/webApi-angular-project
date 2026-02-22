using api_server.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using server_API.BLL;
using server_API.DAL;
using server_API.Mappings;
using server_API.Model;
using System.Text;
using WebApplication1.BLL;
using WebApplication1.BLL.interfaces;
using WebApplication1.DAL;
using WebApplication1.DAL.interfaces;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAutoMapper(typeof(MappingProfile));
//יבוא של השכבות
builder.Services.AddControllers();
builder.Services.AddScoped<IDonorBLL, DonorBLL>();
builder.Services.AddScoped<IDonorDAL, DonorDAL>();
builder.Services.AddScoped<IGiftBLL, GiftBLL>();
builder.Services.AddScoped<IGiftDAL, GiftDAL>();
builder.Services.AddScoped<ILotteryBLL, LotteryBLL>();
builder.Services.AddScoped<ILotteryDAL, LotteryDAL>();
builder.Services.AddScoped<IPurchaserBLL, PurchaserBLL>();
builder.Services.AddScoped<IPurchaserDAL, PurchaserDAL>();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})

.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "ChineseAuction API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

builder.Services.AddDbContext<AppDbContext>(option => option.UseSqlServer("Data Source=feigy;Initial Catalog=Chinese_auction;Integrated Security=True;Encrypt=True;Trust Server Certificate=True"));
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy => policy.AllowAnyOrigin()
                        .AllowAnyHeader()
                        .AllowAnyMethod());
});
builder.Services.AddProblemDetails();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    // בסביבת פיתוח נרצה לראות את השגיאה המלאה
    app.UseDeveloperExceptionPage();
}
else
{
    // בסביבת ייצור נרצה להשתמש בטיפול שגיאות מובנה שמחזיר תשובה יפה ללקוח
    app.UseExceptionHandler();
}

app.UseStatusCodePages(); // מטפל בשגיאות כמו 404 (דף לא נמצא) בצורה אחידה
app.UseCors("AllowAll");


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // 1️⃣ קח את כל המשתמשים לרשימה בזיכרון
    var users = db.Users.AsEnumerable().ToList();

    // 2️⃣ מצא כפילויות לפי UserName (מבלי לגעת במנהל)
    var duplicates = users
        .Where(u => u.Role != "manager")          // שמור על מנהלים
        .GroupBy(u => u.UserName)
        .SelectMany(g => g.Skip(1))              // משאיר את הראשון מכל UserName
        .ToList();

    // 3️⃣ הפוך את ה־UserName של הכפילויות לייחודי
    foreach (var dup in duplicates)
    {
        dup.UserName = dup.UserName + "_dup_" + dup.Id;
    }

    db.SaveChanges();

    // 4️⃣ ודא שיש מנהל אם אין
    if (!db.Users.Any(u => u.Role == "manager"))
    {
        var admin = new User
        {
            Name = "Admin",
            Email = "admin@gmail.com",
            UserName = "admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Role = "manager",
            phone = "0583299284",
            adress = "cfvgbhnj"
        };
        db.Users.Add(admin);
        db.SaveChanges();
    }
}





app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
 

