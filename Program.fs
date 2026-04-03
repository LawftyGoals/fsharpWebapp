module fsharpWebapp.Program
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.Configuration
open FsToolkit.ErrorHandling
open Microsoft.Extensions.DependencyInjection
open Npgsql.FSharp
open Giraffe
open DBService

type CustomerErrors =
       | CustomersNotFound
       | CustomerNotFound
       
       member this.Description =
           match this with
           | CustomersNotFound -> "No customers from query call."
           | CustomerNotFound -> "No customer from query call"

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

let customer id next (ctx:HttpContext) =
    task {
        let! customer = ctx.GetService<DBService>().getCustomerById(id)
        
        let validCustomer = customer |> Result.requireSome CustomerNotFound
        match validCustomer with
        | Error errorCode -> return! RequestErrors.BAD_REQUEST errorCode.Description next ctx
        | Ok validCustomer -> return! json validCustomer next ctx
    }

let sayHello next (ctx: HttpContext) =
    let txt =  "Hello world" 
    text txt next ctx

let giraffeApp = 
    choose
        [
            GET >=> route "/" >=> sayHello
            GET >=> route "/customers" >=> customers
            GET >=> routef "/customer/%i"  customer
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