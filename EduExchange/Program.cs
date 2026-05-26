using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    
    if (!db.Users.Any())
    {
        db.Users.Add(new User { Username = "admin", PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"), FullName = "Админ", Role = UserRole.Admin });
        db.Users.Add(new User { Username = "teacher", PasswordHash = BCrypt.Net.BCrypt.HashPassword("teacher123"), FullName = "Преподаватель", Role = UserRole.Teacher });
        db.Users.Add(new User { Username = "student", PasswordHash = BCrypt.Net.BCrypt.HashPassword("student123"), FullName = "Студент", Role = UserRole.Student });
        db.Groups.Add(new Group { Name = "ИС-21", Description = "Информационные системы" });
        await db.SaveChangesAsync();
    }
}

app.UseStaticFiles();

app.MapGet("/", async context =>
{
    var cookie = context.Request.Cookies["uid"];
    if (!string.IsNullOrEmpty(cookie)) { context.Response.Redirect("/chat"); return; }
    
    string html = @"<!DOCTYPE html>
<html><head>
<meta charset='UTF-8'>
<meta name='viewport' content='width=device-width'>
<title>EduExchange</title>
<link href='https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css' rel='stylesheet'>
<style>body{font-family:system-ui;background:#f0f2f5}.box{max-width:380px;margin:80px auto;border-radius:12px;box-shadow:0 4px 20px rgba(0,0,0,0.1)}</style>
</head><body>
<div class='container'><div class='box p-4'>
<h3 class='text-center'>EduExchange</h3>
<p class='text-center text-muted mb-4'>Вход в систему</p>
<div class='mb-3'><input type='text' id='login' class='form-control form-control-lg' placeholder='Ваш логин'></div>
<div class='mb-3'><input type='password' id='pass' class='form-control form-control-lg' placeholder='Ваш пароль'></div>
<div id='err' class='alert alert-danger d-none'></div>
<button onclick='go()' class='btn btn-primary btn-lg w-100'>Войти</button>
<hr><small class='text-muted'><b>Тестовые:</b> admin/admin123</small>
</div></div>
<script>
async function go(){
    var l = document.getElementById('login').value;
    var p = document.getElementById('pass').value;
    var err = document.getElementById('err');
    if(!l || !p){
        err.textContent = 'Заполните все поля';
        err.classList.remove('d-none');
        return;
    }
    err.classList.add('d-none');
    try{
        var res = await fetch('/login-api', {
            method: 'POST',
            headers: {'Content-Type': 'application/json'},
            body: JSON.stringify({username: l, password: p})
        });
        if(res.ok) location.href = '/chat';
        else {
            err.textContent = 'Неверный логин или пароль';
            err.classList.remove('d-none');
        }
    }catch(e){
        err.textContent = 'Ошибка';
        err.classList.remove('d-none');
    }
}
document.getElementById('pass').addEventListener('keypress', function(e){
    if(e.key == 'Enter') go();
});
</script>
</body></html>";
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync(html);
});

app.MapPost("/login-api", async context =>
{
    var body = await context.Request.ReadFromJsonAsync<LoginDto>();
    if (body == null) { context.Response.StatusCode = 400; return; }
    
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    var user = db.Users.FirstOrDefault(u => u.Username == body.Username);
    if (user == null || !BCrypt.Net.BCrypt.Verify(body.Password, user.PasswordHash))
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Неверно");
        return;
    }
    
    context.Response.Cookies.Append("uid", user.Id.ToString(), new CookieOptions { Expires = DateTimeOffset.Now.AddDays(7) });
    context.Response.WriteAsync("OK");
});

app.MapGet("/chat", async context =>
{
    var cookie = context.Request.Cookies["uid"];
    if (string.IsNullOrEmpty(cookie) || !int.TryParse(cookie, out int uid)) { context.Response.Redirect("/"); return; }
    
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    
    var me = db.Users.Find(uid);
    var users = db.Users.Where(u => u.Id != uid).ToList();
    
    string contactsList = "";
    foreach(var u in users) {
        var role = u.Role == UserRole.Student ? "Студент" : u.Role == UserRole.Teacher ? "Преподаватель" : "Админ";
        string item = $"<a href='javascript:void(0)' onclick='openChat({u.Id}, \"{u.FullName.Replace("\"","\\\"")}\")' class='list-group-item list-group-item-action'>{u.FullName}<br><small class='text-muted'>{role}</small></a>";
        contactsList += item;
    }
    
    string html = $@"<!DOCTYPE html>
<html><head>
<meta charset='UTF-8'>
<meta name='viewport' content='width=device-width'>
<title>Чат - EduExchange</title>
<link href='https://cdn.jsdelivr.net/npm/bootstrap@5.3.0/dist/css/bootstrap.min.css' rel='stylesheet'>
</head><body class='bg-light'>
<nav class='navbar navbar-dark bg-dark'><div class='container'><span class='navbar-brand'>EduExchange - {me?.FullName}</span><a href='/logout' class='btn btn-outline-light'>Выйти</a></div></nav>
<div class='container mt-4'><div class='row'><div class='col-4'>
<div class='card'><div class='card-header'>Контакты</div><div class='list-group list-group-flush'>{contactsList}</div></div>
</div><div class='col-8'>
<div class='card'><div class='card-header' id='chatHeader'>Выберите собеседника</div>
<div class='card-body' id='msgBox' style='height:350px;overflow-y:auto'></div>
<div class='card-footer'><input type='text' id='msgInput' class='form-control' placeholder='Введите сообщение...'><button onclick='sendMsg()' class='btn btn-primary mt-2'>Отправить</button></div></div>
</div></div></div>
<script>
var toUid = 0;
function openChat(uid, name){{toUid = uid; document.getElementById('chatHeader').innerText = 'Чат с ' + name; loadMsgs();}}
async function loadMsgs(){{if(toUid == 0) return; var r = await fetch('/msgs?with=' + toUid); if(r.ok) document.getElementById('msgBox').innerHTML = await r.text();}}
async function sendMsg(){{if(toUid == 0) return; var txt = document.getElementById('msgInput').value; if(!txt) return; await fetch('/send-msg', {{method:'POST',headers:{{'Content-Type':'application/json'}},body:JSON.stringify({{to:toUid, text:txt}})}}); document.getElementById('msgInput').value = ''; loadMsgs();}}
document.getElementById('msgInput').addEventListener('keypress', function(e){{if(e.key == 'Enter') sendMsg();}});
</script>
</body></html>";
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.WriteAsync(html);
});

app.MapPost("/send-msg", async context =>
{
    var cookie = context.Request.Cookies["uid"];
    if (string.IsNullOrEmpty(cookie) || !int.TryParse(cookie, out int myId)) { context.Response.StatusCode = 401; return; }
    
    var body = await context.Request.ReadFromJsonAsync<MsgDto>();
    if (body == null || body.To == 0) { context.Response.StatusCode = 400; return; }
    
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Messages.Add(new Message { SenderId = myId, ReceiverId = body.To, Content = body.Text, CreatedAt = DateTime.Now });
    await db.SaveChangesAsync();
});

app.MapGet("/msgs", async context =>
{
    var cookie = context.Request.Cookies["uid"];
    if (string.IsNullOrEmpty(cookie) || !int.TryParse(cookie, out int myId)) { context.Response.StatusCode = 401; return; }
    if (!int.TryParse(context.Request.Query["with"], out int withId)) return;
    
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var msgs = db.Messages.Where(m => (m.SenderId == myId && m.ReceiverId == withId) || (m.SenderId == withId && m.ReceiverId == myId))
        .OrderBy(m => m.CreatedAt).ToList();
    
    string result = "";
    foreach(var m in msgs)
    {
        string align = m.SenderId == myId ? "text-end" : "text-start";
        string bg = m.SenderId == myId ? "bg-primary text-white" : "bg-light";
        string tc = m.SenderId == myId ? "text-white-50" : "text-muted";
        result += $"<div class='mb-2 {align}'><div class='d-inline-block p-2 rounded {bg}'><div>{System.Net.WebUtility.HtmlEncode(m.Content)}</div><small class={tc}>{m.CreatedAt:HH:mm}</small></div></div>";
    }
    context.Response.ContentType = "text/html";
    await context.Response.WriteAsync(result);
});

app.MapGet("/logout", context => {
    context.Response.Cookies.Delete("uid");
    context.Response.Redirect("/");
    return Task.CompletedTask;
});

app.Run("http://0.0.0.0:5000");

class LoginDto { public string Username { get; set; } public string Password { get; set; } }
class MsgDto { public int To { get; set; } public string Text { get; set; } }