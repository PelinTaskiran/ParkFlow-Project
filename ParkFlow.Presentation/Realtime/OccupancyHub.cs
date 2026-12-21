using Microsoft.AspNetCore.SignalR;

namespace ParkFlow.Presentation.Realtime;

/// <summary>İstemciler yalnızca dinler. Yayınlanan veri herkese açık olduğundan oturum istenmez.</summary>
public class OccupancyHub : Hub;
