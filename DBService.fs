module DBService

open Npgsql.FSharp

type Customer = {
    id: int
    name: string
    email: string
}

type DBService(connection: Sql.SqlProps) =
    member _.getCustomers() =
        task {
            let! customers =
                connection
                |> Sql.query "SELECT id,name,email FROM customers.accounts"
                |> Sql.executeAsync (fun read ->
                        {
                            id = read.int "id"
                            name = read.text "name"
                            email = read.text "email"
                        })
                
            if customers.IsEmpty then
                return None
            else
                return Some customers
            
        }
    