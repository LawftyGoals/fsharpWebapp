module DBService

open Npgsql.FSharp

type Customer = {
    id: int
    name: string
    email: string
}

type DBService(connection: Sql.SqlProps) =
    
    member _.getCustomerCount() =
        task {
            let! count =
                connection
                |> Sql.query "SELECT COUNT(id) AS account_count FROM customers.accounts"
                |> Sql.executeRowAsync (fun read -> read.int64 "account_count")
                
            return count
        }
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
       
    member _.getCustomerById(id: int) =
        task {
            let! customers =
                connection
                |> Sql.query "SELECT id, name, email FROM customers.accounts WHERE id = @id"
                |> Sql.parameters ["@id", Sql.int id]
                |> Sql.executeAsync (fun read ->
                    {
                        id = read.int "id"
                        name = read.text "name"
                        email = read.text "email"
                    })
                
            return customers |> List.tryHead
  
        }
    