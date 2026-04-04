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

let customer next (ctx:HttpContext) =
    task {
        let customerId =
            ctx.TryGetQueryStringValue "id"
            |> Result.requireSome "No customer Id included"
            |> Result.bind (fun result ->
                match System.Int32.TryParse result with
                | true, id -> Ok id
                | _ -> Error "Customer Id must be a valid string")
        
        match customerId with
        | Error msg -> return! RequestErrors.BAD_REQUEST msg next ctx
        | Ok id ->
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
            GET >=> route "/customer" >=> customer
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