# FramedMessageSolution
This is a simple client-server application that was made for Global Payments.

There are two ways of running the applications: manual and through Docker.

## Manual run
To run the applications manually:
1. install .NET 11 and PostgreSQL
2. create a Postgres database using the ./postgres/init-scripts/init.sql file
3. store the connection string for the database in ./FramedMessageServer/appsettings.json (example appsettings.json file can be found in the same directory as appsettings.example.json)
4. navigate into FramedMessageServer and run: "dotnet run [ip] [port]" and change IP and port to actual values (e.g. "dotnet run 127.0.0.1 12000")
5. in another terminal, navigate into FramedMessageClient and run "dotnet run [server IP] [server port] [input file]" and change server IP, server port and input file to actual values (e.g. "dotnet run 127.0.0.1 12000 input/sample-input-ascii.bin")
6. after running both the server and client, data should be written to "FramedMessageTesting/bin/Debug/net11.0/sample-output-utf8-[clientId].txt" file, with clientId being some number, and data should be written to the database

## Docker run
To run the applications with Docker:
1. install Docker
2. set server port in ./.env file and client input file in ./compose.yaml under 'services.framed_message_client.environment.INPUT_FILE' (IMPORTANT: file has to be in ./FramedMessageClient/input directory or else client won't be able to find the file)
3. run "docker compose up"