
let fetchConfiguration () =
        ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.Development.json", optional = true, reloadOnChange = true)
            .AddEnvironmentVariables()
            .Build()
            .Get<Config>()


let connectionString = fetchConfiguration().ConnectionStrings


printfn $"str {connectionString}"