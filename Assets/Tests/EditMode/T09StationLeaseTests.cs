using System;
using System.Linq;
using NUnit.Framework;

public class T09StationLeaseTests
{
    Type Type=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("GardenStationReservations")).First(t=>t!=null);
    object New()=>Activator.CreateInstance(Type);
    object Acquire(object registry,int owner,string station,double now,bool expected=true)
    {
        var args=new object[]{owner,station,now,null};
        Assert.That((bool)Type.GetMethod("TryAcquire").Invoke(registry,args),Is.EqualTo(expected));return args[3];
    }
    bool Call(object registry,string method,object token,double? now=null)=>(bool)Type.GetMethod(method).Invoke(registry,now.HasValue?new[]{token,(object)now.Value}:new[]{token});
    [Test] public void ExclusiveStationAndGlobalCapAlsoLimitOneOwner()
    {
        object r=New();Acquire(r,1,"table",0);Acquire(r,2,"table",0,false);Acquire(r,1,"well",0,false);
        Acquire(r,2,"observation",0);Acquire(r,3,"well",0,false);
    }
    [Test] public void RenewalExpiresAtBoundaryAndOldTokenCannotReleaseNewOwner()
    {
        object r=New();var old=Acquire(r,1,"table",0);
        Assert.That(Call(r,"Renew",old,2),Is.True);Assert.That(Call(r,"Owns",old,11.999),Is.True);
        Assert.That(Call(r,"Renew",old,12),Is.False);var replacement=Acquire(r,2,"table",12);
        Assert.That(Call(r,"Release",old),Is.False);Assert.That(Call(r,"Owns",replacement,12),Is.True);
    }
    [Test] public void SameOwnerReplacementAlsoRejectsOldGeneration()
    {
        object r=New();var old=Acquire(r,1,"table",0);Assert.That(Call(r,"Release",old),Is.True);
        var replacement=Acquire(r,1,"table",0);Assert.That(Call(r,"Release",old),Is.False);
        Assert.That(Call(r,"Owns",replacement,0),Is.True);
        Type.GetMethod("ReleaseOwner").Invoke(r,new object[]{1});Assert.That(Call(r,"Owns",replacement,0),Is.False);
        Assert.That(Call(r,"Release",replacement),Is.False);
    }
    [Test] public void DisabledOwnerAndStaleLeasesNeverDeadlockOneHundredChanges()
    {
        object r=New();for(int i=0;i<100;i++)
        {
            double now=i*11;var a=Acquire(r,1,"table",now);var b=Acquire(r,2,"observation",now);
            Assert.That(Call(r,"Renew",a,now+2),Is.True);
            Type.GetMethod("ReleaseOwner").Invoke(r,new object[]{1});
            Assert.That(Call(r,"Release",a),Is.False);Acquire(r,3,"table",now+2);
            Assert.That(Call(r,"Owns",b,now+10),Is.False);
            Type.GetMethod("ReleaseOwner").Invoke(r,new object[]{3});
        }
    }
    [Test] public void CadenceIsDeterministicAndWithinTwentyToFortyFiveSeconds()
    {
        var method=Type.GetMethod("RestSeconds");
        for(int seed=0;seed<8;seed++)for(int i=0;i<100;i++)
        {
            var args=new object[]{seed,i};var delay=(float)method.Invoke(null,args);
            Assert.That(delay,Is.InRange(20f,45f));Assert.That(method.Invoke(null,args),Is.EqualTo(delay));
        }
    }
    [Test] public void InvalidOwnersAndNonFiniteClocksCannotConsumeCapacity()
    {
        object r=New();Acquire(r,0,"table",0,false);Acquire(r,1,"",0,false);Acquire(r,1,"table",double.NaN,false);
        Acquire(r,1,"table",double.PositiveInfinity,false);Acquire(r,1,"table",0);Acquire(r,2,"well",0);
    }
}
