using System;
using System.Collections.Generic;

/// <summary>Presentation-only, scene-local leases. Tokens prevent a stale owner releasing a replacement.</summary>
public sealed class GardenStationReservations
{
    public const double LeaseSeconds = 10;
    public const double RenewalSeconds = 2;
    public const int MaxStrongActivities = 2;
    public readonly struct Lease
    {
        public readonly int Owner, Generation;
        public readonly string Station;
        public Lease(int owner, string station, int generation) { Owner=owner; Station=station; Generation=generation; }
    }
    sealed class Entry { public Lease lease; public double expires; }
    readonly Dictionary<string,Entry> entries = new Dictionary<string,Entry>(StringComparer.Ordinal);
    readonly List<string> expired = new List<string>();
    int generation;
    public void Expire(double now)
    {
        expired.Clear();
        foreach(var pair in entries) if(pair.Value.expires<=now) expired.Add(pair.Key);
        foreach(var key in expired) entries.Remove(key);
    }
    public int Count(double now) { Expire(now); return entries.Count; }
    public bool TryAcquire(int owner,string station,double now,out Lease lease)
    {
        lease=default;
        if(owner==0 || string.IsNullOrEmpty(station) || double.IsNaN(now) || double.IsInfinity(now)) return false;
        Expire(now);
        // One owner cannot hold a second station or extend an expired generation accidentally.
        foreach(var entry in entries.Values) if(entry.lease.Owner==owner) return false;
        if(entries.ContainsKey(station) || entries.Count>=MaxStrongActivities) return false;
        lease=new Lease(owner,station,++generation);
        entries.Add(station,new Entry{lease=lease,expires=now+LeaseSeconds}); return true;
    }
    public bool Owns(Lease lease,double now)
    {
        Expire(now);
        return lease.Station!=null && entries.TryGetValue(lease.Station,out var e) && e.lease.Owner==lease.Owner && e.lease.Generation==lease.Generation;
    }
    public bool Renew(Lease lease,double now)
    {
        if(!Owns(lease,now)) return false;
        entries[lease.Station].expires=now+LeaseSeconds; return true;
    }
    public bool Release(Lease lease)
    {
        if(lease.Station==null || !entries.TryGetValue(lease.Station,out var e) || e.lease.Owner!=lease.Owner || e.lease.Generation!=lease.Generation) return false;
        return entries.Remove(lease.Station);
    }
    public void ReleaseOwner(int owner)
    {
        expired.Clear();foreach(var pair in entries) if(pair.Value.lease.Owner==owner) expired.Add(pair.Key);
        foreach(var key in expired) entries.Remove(key);
    }
    public static float RestSeconds(int seed,int cycle)
    {
        unchecked { uint x=(uint)seed ^ ((uint)cycle+1)*747796405u; x=(x^(x>>16))*2246822519u; x^=x>>13; return 20+(x%25001)/1000f; }
    }
}
