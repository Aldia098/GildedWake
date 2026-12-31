// ECommonsMain.Init runs once in the host before any navigation request.
// Never ask Dalamud to create or inject services from a framework tick:
// it waits for service resolution on the very thread that is making the request.
global using Svc = ECommons.DalamudServices.Svc;
