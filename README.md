To start 3 exchange simulation servers (Alpha, Beta and Gamma) run StartServers/start_servers.ps1
To stop servers run stop_servers.ps1
Initial message rate : 20 messages per second

=== ExchangeCore ===
DTOs of messages

=== AlphaServer ===
Websocket connection: ws://localhost:5001/ws
Endpoints:
http://localhost:5001/control/disconnect - disconnects all ws connections
http://localhost:5001/control/rate?rate=1000 - sets rate to 1000 msgs/sec
http://localhost:5001/control/duplicate?enable=true - starts duplication simulation (some messages will be duplicated)

=== BetaServer ===
Websocket connection: ws://localhost:5002/ws
Endpoints:
http://localhost:5002/control/disconnect - disconnects all ws connections
http://localhost:5002/control/rate?rate=1000 - sets rate to 1000 msgs/sec
http://localhost:5002/control/duplicate?enable=true - starts duplication simulation (some messages will be duplicated)

=== GammaServer ===
Websocket connection: ws://localhost:5003/ws
Endpoints:
http://localhost:5003/control/disconnect - disconnects all ws connections
http://localhost:5003/control/rate?rate=1000 - sets rate to 1000 msgs/sec
http://localhost:5003/control/duplicate?enable=true - starts duplication simulation (some messages will be duplicated)
