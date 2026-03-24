
open System
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Configuration
open FsToolkit.ErrorHandling
open Npgsql.FSharp
open Giraffe
open System.IO


type CustomerAccount = {
    id: int
    name: string
    email: string
    passwd_hash: string
    deleted: bool
}

[<CLIMutable>]
type Connection = {
    Host:string
    Port: int16
    Database: string
    Username: string
    Password: string
}

[<CLIMutable>]
type DefaultConnectionSTR = {
    DefaultConnection: string
}
[<CLIMutable>]
type Config = {
    ConnectionStrings: DefaultConnectionSTR
}


let fetchConfiguration () =
        ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.Development.json", optional = true, reloadOnChange = true)
            .AddEnvironmentVariables()
            .Build()
            .Get<Config>()


let connectionString = fetchConfiguration().ConnectionStrings


printfn $"str {connectionString}"

let cstr =
    Sql.host "localhost"
    |> Sql.database "coffe_chain"
    |> Sql.username "postgres"
    |> Sql.password "password"
    |> Sql.port 5432
    |> Sql.formatConnectionString

let getAllCustomers (cntstr: string) = 
    cntstr
    |> Sql.connect
    |> Sql.query "SELECT * FROM customers.accounts"
    |> Sql.executeAsync (fun read ->
        {
            id = read.int "id"
            name = read.text "name"
            email = read.text "email"
            passwd_hash = read.text "passwd_hash"
            deleted = read.bool "deleted"

        })


let customers next (ctx:HttpContext) =
    task {
        let! custs = getAllCustomers connectionString.DefaultConnection
        let first = custs[0].name

        return! text first next ctx
    }

let sayHello next (ctx: HttpContext) =
    let txt =  "Hello world" 
    text txt next ctx

let giraffeApp = 
    choose
        [
            GET >=> route "/" >=> sayHello
            GET >=> route "/customers" >=> customers
        ]


let builder = WebApplication.CreateBuilder()
builder.Services.AddGiraffe() |> ignore

let app = builder.Build()
app.UseGiraffe giraffeApp

app.Run()