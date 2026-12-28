
using Microsoft.AspNetCore.Authentication.JwtBearer;// This namespace is used for JWT Bearer authentication.// Bearer means: whoever brings the token gets entry.
using Microsoft.IdentityModel.Tokens;// This namespace gives classes like SymmetricSecurityKey and TokenValidationParameters.// These classes are used to validate the token.
using System.Text;// This namespace is used for Encoding.UTF8.// It is needed to convert the secret key string into bytes.
using System.IdentityModel.Tokens.Jwt;// This namespace is used to create a JWT token.// It has JwtSecurityToken and JwtSecurityTokenHandler classes.
using System.Security.Claims;// This namespace is used for Claims.// Claim means user information stored inside the token.
using MiddlewareDemo;// This is our own project namespace.// The Middleware3 class is inside this namespace.


// Create the application builder.
// The builder is used to register services and read configuration.
// Example: appsettings.json is read from here.
var builder = WebApplication.CreateBuilder(args);

// Add Authentication service in the application.
// Authentication means: who is the user?
// Here we are saying authentication will happen using JWT Bearer token.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)

    // Add JWT Bearer settings.
    // Every request token will be checked using these settings.
    .AddJwtBearer(options =>
    {
        // TokenValidationParameters means rules to check the token.
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Check if the token was created by the correct server.
            ValidateIssuer = true,

            // Check if the token was created for our application only.
            ValidateAudience = true,

            // Check if the token is expired or not.
            ValidateLifetime = true,

            // Check if the token signature is correct or not.
            // If someone changes the token, the signature will fail.
            ValidateIssuerSigningKey = true,

            // Valid issuer value is coming from appsettings.json.
            // The same issuer is used while creating the token.
            ValidIssuer = builder.Configuration["Jwt:Issuer"],

            // Valid audience value is coming from appsettings.json.
            // The same audience is used while creating the token.
            ValidAudience = builder.Configuration["Jwt:Audience"],

            // Secret key is coming from appsettings.json.
            // The same key is used to sign the token and to verify it.
            // Encoding.UTF8.GetBytes converts the string into bytes.
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };
    });

// Add Authorization service in the application.
// Authorization means: does the user have permission for this endpoint?
// Authentication happens first, authorization happens after that.
builder.Services.AddAuthorization();

// Build the application.
// After this, we create the middleware pipeline.
// Middleware means steps that run between request and response.
var app = builder.Build();

//https://localhost:7234/TextFile.txt?key=123

//Redirection from http to htpps
// If the user comes on http, send them to https.
// Token should always be sent on https, otherwise it can be stolen on the way.
app.UseHttpsRedirection();

//Middleware1
// This is inline middleware, written directly without creating a class.
// Every request will come here first.
app.Use(async (context, next) =>
{
    // Create a list to store middleware steps for this request.
    // Example steps: Middleware1 in, Middleware3 in, Middleware3 out, Middleware1 out.
    var steps = new List<string>();

    // Save this list in HttpContext.Items.
    // HttpContext.Items is used to share data between middlewares.
    // Middleware3 will read this same list and add its steps in it.
    context.Items["MiddlewareSteps"] = steps;

    // Add Middleware1 entry step in the list.
    // This step will be shown in UI output box.
    steps.Add("1 Middleware1 in");

    // This line will print in server console when the request comes.
    Console.WriteLine("1. Request has come to first middleware");

    // Save the original response body.
    // Response body is the actual data sent to browser.
    var originalBody = context.Response.Body;

    // Create a temporary memory stream.
    // We will first write response in this temporary place.
    // This is called response buffering.
    // Buffering is needed because we want to add a header at the end.
    // Header cannot be added after response is already sent to browser.
    using var buffer = new MemoryStream();

    // Tell ASP.NET Core to write response in our buffer, not directly to browser.
    context.Response.Body = buffer;

    // next() means call the next middleware in the pipeline.
    // If next() is not called, the request will stop here only.
    // This is called short-circuit.
    // await means wait till all next middlewares and endpoint finish their work.
    await next();

    // Add Middleware1 exit step in the list.
    // This line runs when response comes back.
    // That is why middleware can do work before and after the request.
    steps.Add("6 Middleware1 out");

    // This line will print in server console when response goes back.
    Console.WriteLine("6. Response left from first middleware");

    // Restore the original response body.
    // Now actual response will go to browser from here.
    context.Response.Body = originalBody;

    // Send middleware steps to browser in response header.
    // Header name is X-Middleware-Trace.
    // string.Join connects all steps with " | " in between.
    // Example: 1 Middleware1 in | 3 Middleware3 in | 4 Middleware3 out | 6 Middleware1 out
    // JavaScript will read this header and show it in output box.
    context.Response.Headers["X-Middleware-Trace"] = string.Join(" | ", steps);

    // Move buffer reading position to starting point.
    // Without this, copying will start from end and no data will copy.
    buffer.Seek(0, SeekOrigin.Begin);

    // Copy buffered response to actual response body.
    // After this, browser will receive the response.
    await buffer.CopyToAsync(originalBody);
});

//Commented because lerning JWT instead of this key
//Middleware2
// This was the old way, we had to send ?key=123 in the URL.
// Now we are learning JWT, so this is commented out.
//app.Use(async (context, next) =>
//{
//    Console.WriteLine("2. Request has come to second middleware");
//    if (context.Request.Query["key"] != "123")
//    {
//        Console.WriteLine("Galat key, yahi rok diya");
//        context.Response.StatusCode = 401;
//        await context.Response.WriteAsync("Ruk ja bhai, key galat hai");
//        return; // next() bulaya hi nahi, yahi short-circuit hai
//    }

//    Console.WriteLine("Key sahi hai, aage jao");
//    await next();
//    Console.WriteLine("5. Response left from second middleware");
//});

// UseRouting means check the URL and decide which endpoint will run.
// Example: /login will run login endpoint, /secret will run secret endpoint.
app.UseRouting();

// UseDefaultFiles means when the user opens only /,
// automatically give the wwwroot/index.html file.
// Because of this, the UI opens in the browser.
app.UseDefaultFiles();

//It will shortcircuit if static file is find, if not it will move to next middle ware
// Static files means files like index.html, css, js and images.
// These files are served from the wwwroot folder.
// No token is needed for these files, so this is before authentication.
app.UseStaticFiles();

// UseAuthentication means check the token.
// It searches for the Bearer token in the Authorization header.
// If the token is correct, user information is set in the context.
// If the token is wrong or missing, the user stays anonymous.
app.UseAuthentication();

// UseAuthorization means check the permission.
// If the endpoint has RequireAuthorization and the user is not logged in,
// 401 Unauthorized response is sent from here only.
// The request does not reach the endpoint. This is also short-circuit.
app.UseAuthorization();

//updated below inline middle ware to class based middle ware for learning
//Middleware3
// Earlier this was inline middleware, now it is converted into a class.
// In real projects, class based middleware is used.
//app.Use(async (context, next) =>
//{
//    Console.WriteLine("3. Request has come to third middleware");
//    await next();
//    Console.WriteLine("4. Response left from third middleware");
//});

// This line adds the Middleware3 class into the pipeline.
// The InvokeAsync method inside the class will run.
app.UseMiddleware<Middleware3>();

// This was the old root endpoint.
// Now the UI opens on /, so this is commented out.
//app.MapGet("/", () => "Hello World!");

// This is a protected endpoint.
// Only a user with a valid token can open it.
app.MapGet("/secret", () => "Ye sirf token walo ke liye hai")

   // RequireAuthorization means no entry without login.
   // If token is missing or wrong, the user will get 401.
   .RequireAuthorization();

// This endpoint is used for login.
// User will send username and password in JSON format.
// Example: { "username": "admin", "password": "1234" }
app.MapPost("/login", (LoginRequest request) =>
{
    // Check if username and password are correct.
    // Right now this is hardcoded only for learning.
    // In a real project, we will check the user from the database.
    if (request.Username != "admin" || request.Password != "1234")

        // If username or password is wrong, return 401 Unauthorized.
        return Results.Unauthorized();

    // Claims means information stored inside the token.
    // Anyone can read claims, so never store password in claims.
    var claims = new[]
    {
        // Store username inside the token.
        // Later the API can know which user is calling the API.
        new Claim(ClaimTypes.Name, request.Username),

        // Jti means JWT ID.
        // It gives a unique ID to every token.
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };

    // Read the secret key from appsettings.json.
    // This key is used to sign the token.
    // Encoding.UTF8.GetBytes converts the string key into bytes.
    var key = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!));

    // SigningCredentials tells how the token will be signed.
    // HmacSha256 is the algorithm used for the signature.
    // If someone changes token data, the signature will not match.
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    // Create the JWT token object.
    var token = new JwtSecurityToken(

        // Issuer means who created this token.
        // Example: our API server.
        issuer: builder.Configuration["Jwt:Issuer"],

        // Audience means who will use this token.
        // Example: our frontend application.
        audience: builder.Configuration["Jwt:Audience"],

        // Add user information inside the token.
        claims: claims,

        // Token will expire after 1 hour.
        // After expiry, the user has to login again.
        expires: DateTime.UtcNow.AddHours(1),

        // Add signature to the token using the secret key.
        signingCredentials: creds);

    // Convert the token object into string format.
    // This string is the actual JWT token like eyJhbGciOi...
    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

    // Return the token to the frontend in JSON format.
    // Example: { "token": "eyJhbGciOi..." }
    // Frontend will save this token and send it in the Authorization header.
    return Results.Ok(new { token = tokenString });
});

// Run the application.
// After this, the server starts and listens for requests.
app.Run();

// This record is used to receive login data from the frontend.
// Frontend will send JSON, ASP.NET Core will convert it into this object.
// Example JSON: { "username": "admin", "password": "1234" }
record LoginRequest(string Username, string Password);