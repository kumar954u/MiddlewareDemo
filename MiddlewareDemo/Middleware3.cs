// This is our project namespace.
// Program.cs uses this namespace to find Middleware3 class.
namespace MiddlewareDemo
{
    // This is a class based middleware.
    // In real projects, middleware is mostly written like this only.
    // It is added in Program.cs using app.UseMiddleware<Middleware3>();
    public class Middleware3
    {
        // _next means the next step in the middleware pipeline.
        // RequestDelegate is the type of that next step.
        // readonly means this value is set only once, in constructor.
        private readonly RequestDelegate _next;

        // Constructor runs one time when application starts.
        // ASP.NET Core gives the next middleware in this constructor.
        public Middleware3(RequestDelegate next)
        {
            // Save next middleware in _next variable.
            // Later we will call it from InvokeAsync method.
            _next = next;
        }

        // This method runs for every request that reaches this middleware.
        // Name InvokeAsync is fixed, ASP.NET Core searches for this name.
        // HttpContext contains full request and response information.
        public async Task InvokeAsync(HttpContext context)
        {
            // Get the same steps list which was created by Middleware1.
            // HttpContext.Items is used to share data between middlewares.
            // If list is not found, steps will be null.
            var steps = context.Items["MiddlewareSteps"] as List<string>;

            // Add Middleware3 entry step in the list.
            // ?. means add only if steps is not null.
            // This step will be shown in UI output box.
            steps?.Add("3 Middleware3 in");

            // Print message in server console.
            // This line runs before calling next middleware.
            Console.WriteLine("3. Request has come to third class based middleware");

            // Call next step in the pipeline.
            // If we do not call _next, request will stop here only.
            // That is called short-circuit.
            // await means wait till next steps and endpoint finish their work.
            await _next(context);

            // Add Middleware3 exit step in the list.
            // This step will also be shown in UI output box.
            steps?.Add("4 Middleware3 out");

            // Print message in server console.
            // This line runs after response comes back from endpoint.
            Console.WriteLine("4. Response left from third class based middleware");
        }
    }
}