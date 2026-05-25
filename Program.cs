var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();

app.MapGet("/api/quote", () =>
{
    var quotes = new[]
    {
        new { quote = "The only way to do great work is to love what you do.", author = "Steve Jobs" },
        new { quote = "In the middle of every difficulty lies opportunity.", author = "Albert Einstein" },
        new { quote = "It does not matter how slowly you go as long as you do not stop.", author = "Confucius" },
        new { quote = "Life is what happens when you're busy making other plans.", author = "John Lennon" },
        new { quote = "The future belongs to those who believe in the beauty of their dreams.", author = "Eleanor Roosevelt" },
        new { quote = "Spread love everywhere you go. Let no one ever come to you without leaving happier.", author = "Mother Teresa" },
        new { quote = "When you reach the end of your rope, tie a knot in it and hang on.", author = "Franklin D. Roosevelt" },
        new { quote = "Always remember that you are absolutely unique. Just like everyone else.", author = "Margaret Mead" },
        new { quote = "Don't judge each day by the harvest you reap but by the seeds that you plant.", author = "Robert Louis Stevenson" },
        new { quote = "The best time to plant a tree was 20 years ago. The second best time is now.", author = "Chinese Proverb" },
        new { quote = "An unexamined life is not worth living.", author = "Socrates" },
        new { quote = "Spread your wings and let the fairy in you fly!", author = "Author Unknown" },
        new { quote = "You will face many defeats in life, but never let yourself be defeated.", author = "Maya Angelou" },
        new { quote = "The greatest glory in living lies not in never falling, but in rising every time we fall.", author = "Nelson Mandela" },
        new { quote = "In the end, it's not the years in your life that count. It's the life in your years.", author = "Abraham Lincoln" },
        new { quote = "Never let the fear of striking out keep you from playing the game.", author = "Babe Ruth" },
        new { quote = "Life is either a daring adventure or nothing at all.", author = "Helen Keller" },
        new { quote = "Many of life's failures are people who did not realize how close they were to success when they gave up.", author = "Thomas A. Edison" },
        new { quote = "You have brains in your head. You have feet in your shoes. You can steer yourself any direction you choose.", author = "Dr. Seuss" },
        new { quote = "If life were predictable it would cease to be life and be without flavor.", author = "Eleanor Roosevelt" },
        new { quote = "If you look at what you have in life, you'll always have more.", author = "Oprah Winfrey" },
        new { quote = "If you want to live a happy life, tie it to a goal, not to people or things.", author = "Albert Einstein" },
        new { quote = "Whoever is happy will make others happy too.", author = "Anne Frank" },
        new { quote = "Do not go where the path may lead, go instead where there is no path and leave a trail.", author = "Ralph Waldo Emerson" },
    };

    var random = new Random();
    return Results.Json(quotes[random.Next(quotes.Length)]);
});

app.Run();
