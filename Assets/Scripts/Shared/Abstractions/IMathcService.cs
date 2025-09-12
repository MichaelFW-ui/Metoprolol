using System.Collections;
using Unity.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Threading;
using System.Threading.Tasks;
using Networking.Protocol;
public interface IMatchService
{
    void OnMjaiBatchReceived(MjaiBatchDto batch);
    void OnMatchEventsReceived(List<string> matchEvents);

        Task<(bool ok, string err)> DiceRequest(CancellationToken ct = default);
}