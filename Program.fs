module fsharpWebapp.Program
open System
open System.Data
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Configuration
open FsToolkit.ErrorHandling
open Microsoft.Extensions.DependencyInjection
open Npgsql.FSharp
open Giraffe
open DBService
open System.IO
open System.Text.Json


type CustomerAccount = {
    id: int
    name: string
    email: string
    passwd_hash: string
}

type CustomerErrors =
       | CustomersNotFound
       
       member this.Description =
           match this with
           | CustomersNotFound -> "No customers from query call."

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

(*
let fetchConfiguration =
    ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional = true, reloadOnChange = true)
        .AddEnvironmentVariables()
        .Build()
        .Get<Config>()

let getDefaultConnectionString =
    fetchConfiguration.ConnectionStrings.DefaultConnection

let getAllCustomers=
    task {
        let! customers =
            getDefaultConnectionString
            |> Sql.connect
            |> Sql.query "SELECT id,name,email,passwd_hash FROM customers.accounts"
            |> Sql.executeAsync (fun read ->
                {
                    id = read.int "id"
                    name = read.text "name"
                    email = read.text "email"
                    passwd_hash = read.text "passwd_hash"
                })
            
        if customers.IsEmpty then
            return None
        else
            return Some customers
            
        
        
    }
*)
let customers next (ctx:HttpContext) =
    task {
        let! customers =
            ctx.GetService<DBService>().getCustomers()
        let validCustomers =
            customers
            |> Result.requireSome CustomersNotFound
        match validCustomers with
        | Error errorCode -> return! RequestErrors.BAD_REQUEST errorCode.Description next ctx
        | Ok validCustomers -> return! json validCustomers next ctx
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

let defaultConnectionStr = builder.Configuration.GetValue<string>("ConnectionStrings:DefaultConnection")

let sqlProps =
    defaultConnectionStr
    |> Sql.connect
    

builder.Services
    .AddGiraffe()
    .AddSingleton(sqlProps)
    .AddScoped<DBService>()
    |> ignore


let app = builder.Build()
app.UseGiraffe giraffeApp

app.Run()