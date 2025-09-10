using Microsoft.Playwright;

class Program
{
    public static async Task Main()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false,
            SlowMo = 200  // Helps visualize issues
        });

        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();

        // 1.--- LOGIN ---
        await page.GotoAsync("https://demo.snipeitapp.com/login");
        await page.FillAsync("input[name='username']", "admin");
        await page.FillAsync("input[name='password']", "password");
        await page.ClickAsync("button[type='submit']");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Console.WriteLine("🔐 Logged in successfully!");


        // 2. --- CREATE ASSET ---
        await page.ClickAsync("body > div.wrapper > header > nav > div.navbar-custom-menu > ul > li:nth-child(7) > a");
        await page.ClickAsync("body > div.wrapper > header > nav > div.navbar-custom-menu > ul > li.dropdown.open > ul > li:nth-child(1) > a");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Console.WriteLine("Clicked create new asset!");
        await page.ClickAsync("#select2-company_select-container > span");
        await page.ClickAsync("#select2-company_select-results > li.select2-results__option.select2-results__option--highlighted > div > div:nth-child(2)");
        Console.WriteLine("selected company!");
        await page.WaitForTimeoutAsync(1000);
        
        // Storing the asset tag for later verification
        string assetTag = await page.Locator("#asset_tag").GetAttributeAsync("value") ?? "";
        Console.WriteLine("Generated Asset Tag: " + assetTag);
        await page.ClickAsync("#select2-model_select_id-container > span");
        await page.ClickAsync("#select2-model_select_id-results > li:nth-child(6) > div > div:nth-child(2)");
        Console.WriteLine("selected model!");
        await page.ClickAsync("#select2-status_select_id-container");
        await page.ClickAsync("li.select2-results__option:has-text('Ready to Deploy')");
        Console.WriteLine("selected status!");


        await page.ClickAsync(".select2-selection--single");
        await page.WaitForSelectorAsync(".select2-results__option", new() { Timeout = 5000 });

        // Click on a random user option
        var userOptions = await page.Locator(".select2-results__option:not(:has-text('Select a User'))").AllAsync();
        if (userOptions.Count > 0)
        {
            var randomUser = userOptions[new Random().Next(userOptions.Count)];
            var userName = await randomUser.TextContentAsync();
            await randomUser.ClickAsync();
            Console.WriteLine($"Selected user: {userName}");
        }
        else
        {
            Console.WriteLine("No user options found!");
        }
        Console.WriteLine("selected random user!");
       await page.ClickAsync("button[type='submit']:has-text('Save')");
        Console.WriteLine("Form submitted - checking result...");
        // Waiting for redirect
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        string currentUrl = page.Url;
        Console.WriteLine($"Current URL after submit: {currentUrl}");



        // 3. --- VERIFY ASSET CREATION ---
        // If we're on the hardware list page, the asset was created
        if (currentUrl.Contains("/hardware") && !currentUrl.Contains("/create"))
        {
            Console.WriteLine("Asset created successfully!");

            // Clear any existing search first
            await page.FillAsync("input[type='search']", "");
            await page.WaitForTimeoutAsync(1000);
            // Search for the asset tag
            await page.FillAsync("input[type='search']", assetTag);
            // Waiting for search results to load
            await page.WaitForTimeoutAsync(2000);
            // Or press Enter to trigger search (if needed)
            await page.PressAsync("input[type='search']", "Enter");
            await page.WaitForTimeoutAsync(2000);
            // Using the search box to find our asset
            await page.FillAsync("input[type='search']", assetTag);
            await page.WaitForTimeoutAsync(2000); // Wait for search to process
            // Checking if asset appears in results
            var searchResults = await page.Locator("tbody tr").CountAsync();
            if (searchResults > 0)
            {
                // Get the first result text to see if it contains our asset tag
                var firstRowText = await page.Locator("tbody tr").First.TextContentAsync();
                if (firstRowText?.Contains(assetTag) == true)
                {
                    Console.WriteLine($"Asset {assetTag} found in search results!");
                    Console.WriteLine($"Row data: {firstRowText}");
                }
                else
                {
                    Console.WriteLine("Asset not found in search results");
                }
            }
            else
            {
                Console.WriteLine("No search results found");
            }
        }

        //4. --- VALIDATE HISTORY TAB ---
        Console.WriteLine("Validating in History tab Recent Activity...");
        await page.GotoAsync("https://demo.snipeitapp.com");
        {
            Console.WriteLine($"🔍 Searching for asset tag: {assetTag}");
            await page.FillAsync("input[type='search']", assetTag);
            await page.WaitForTimeoutAsync(2000);
            
            var searchResults = await page.Locator("tbody tr").CountAsync();
            Console.WriteLine($"Found {searchResults} search results");
            
            if (searchResults > 0)
            {
                var firstRowText = await page.Locator("tbody tr").First.TextContentAsync();
                if (firstRowText?.Contains(assetTag) == true)
                {
                    Console.WriteLine($"Asset {assetTag} found in search results!");
                    Console.WriteLine($"Row data: {firstRowText}");
                }
            }
        }
        await browser.CloseAsync();
    }
}
