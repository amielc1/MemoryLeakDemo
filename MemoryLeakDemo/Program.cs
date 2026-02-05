
//using System;
//using System.Collections.Generic;
//using System.Threading.Tasks;

//// The "Leaker": A static cache that never shrinks
//// This is a common pattern for "in-memory cache" gone wrong.
//public static class GlobalCache
//{
//    // This list is a GC Root (because it's static)
//    // and will hold every added object FOREVER.
//    private static readonly List<DataPayload> _cache = new List<DataPayload>();

//    public static void Register(DataPayload payload)
//    {
//        Console.WriteLine($"[Cache] Registering {payload.Id}");
//        _cache.Add(payload);
//    }

//    public static void UnRegister(DataPayload payload)
//    {
//        Console.WriteLine($"[Cache] UnRegistering {payload.Id}");
//        _cache.Remove(payload);
//    }

//    public static int Count => _cache.Count;
//}

//// The "Victim": A heavy object that implements IDisposable
//public class DataPayload : IDisposable
//{
//    // We make it "heavy" so the leak is obvious - 10MB
//    private readonly byte[] _data = new byte[10 * 1024 * 1024]; 
//    public string Id { get; }
//    private bool _isDisposed = false;

//    public DataPayload(string id)
//    {
//        Id = id;
//        Console.WriteLine($"[+] Created Payload: {Id} (10MB)");
//    }

//    public void DoWork()
//    {
//        // Simulate some work
//        _data[0] = 0xFF;
//    }

//    public void Dispose()
//    {
//        if (!_isDisposed)
//        {
//            Console.WriteLine($"[!] Disposed Payload: {Id}");
//            _isDisposed = true;
//            GC.SuppressFinalize(this);
//        }
//    }

//    // A Finalizer (~dtor) is used as a safety net if Dispose() isn't called.
//    // dotMemory will show us that Dispose() was NOT called, 
//    // forcing the object onto the Finalizer Queue, which is slow.
//    ~DataPayload()
//    {
//        Console.WriteLine($"[~] FINALIZER CALLED FOR {Id}. This is bad practice!");
//        // We should call Dispose() here, but the point is
//        // we were forced to get here.
//    }
//}

//// The Main Program Logic
//public class Program
//{
//    public static void ProcessDataWastefully()
//    {
//        Console.WriteLine("Creating and destroying 500MB of temporary garbage...");

//        // This loop creates 500 * 1MB = 500MB of garbage
//        // Each allocation is on the Large Object Heap (LOH)
//        // This is TERRIBLE for performance.
//        for (int i = 0; i < 500; i++)
//        {
//            // Allocate a large buffer
//            byte[] tempBuffer = new byte[1_024_100*50]; // Just over 1MB

//            // Do some "work"
//            tempBuffer[0] = (byte)i;

//            // ... buffer goes out of scope and becomes garbage
//        }
//    }
//    static void Main(string[] args)
//    {
//        Console.WriteLine("Welcome to the dotMemory Leak Demo!");
//        Console.WriteLine("-----------------------------------");
//        Console.WriteLine("Take 'Snapshot 1: Baseline' now in dotMemory, then press any key...");
//        Console.ReadKey();

//        ProcessDataWastefully();

//        Console.ReadKey();
//        Console.ReadKey();

//        CreateLeakingObjects();

//        Console.WriteLine("\nFunction complete. Payloads were created and 'forgotten'.");
//        Console.WriteLine("We expect the GC to clean them up, but it can't.");
//        Console.WriteLine("\nPress any key to force GC.Collect()...");
//        Console.ReadKey();

//        GC.Collect();
//        GC.WaitForPendingFinalizers();
//        GC.Collect();

//        Console.WriteLine("\nGC.Collect() finished.");
//        Console.WriteLine($"Cache now holds: {GlobalCache.Count} items.");
//        Console.WriteLine("\nTake 'Snapshot 2: Leaks' now in dotMemory.");
//        Console.WriteLine("Press any key to exit.");
//        Console.ReadKey();
//    }

//    // This function creates the leaks
//    static void CreateLeakingObjects()
//    {
//        Console.WriteLine("\nCreating 10 leaking objects...");
//        for (int i = 0; i < 10; i++)
//        {
//            var payload = new DataPayload($"Payload-{i}");
//            payload.DoWork();

//            // The two big mistakes:

//            // MISTAKE 1: We register it in a global static list.
//            // This creates a GC Root, so it will never be collected.
//            GlobalCache.Register(payload);

//            //payload.Dispose();

//            GlobalCache.UnRegister(payload);

//            // MISTAKE 2: We "forget" to call Dispose()
//            // There is no 'using' block or explicit .Dispose() call.
//        }
//    }
//}



using System;
using System.Collections.Generic;
using System.Threading;

namespace MemoryLeakDemo
{
    // 1. ה"מדליף" - חי לנצח כי הוא סטטי
    public static class EventPublisher
    {
        // האירוע הסטטי הוא השורש (Root) שמחזיק את כל הנרשמים
        public static event Action? OnSomethingHappened;

        public static void TriggerEvent()
        {
            OnSomethingHappened?.Invoke();
        }
    }

    // 2. ה"דולף" - האובייקט שאנחנו מצפים שייאסף
    public class Subscriber
    {
        // נתונים "כבדים" כדי שנראה את הדליפה בקלות
        private readonly byte[] _data = new byte[1024 * 100]; // 100KB
        public Subscriber()
        {
            for (int i = 0; i < _data.Length-1; i++)
            {
                _data[i] = (byte)(i % 256);
            }
            // זו הבעיה: נרשמים לאירוע סטטי
            EventPublisher.OnSomethingHappened += HandleEvent;
        }

        private void HandleEvent()
        {
            // Do something...
            Console.WriteLine("Event handled by a subscriber.");
        }

        // שימו לב: אין כאן קוד לביטול הרשמה
        // (למשל, ב-Dispose או Finalizer)
    }

    // 3. התוכנית הראשית
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Press any key to create 1,000 leaking subscribers...");
            Console.ReadKey();

            CreateLeakingObjects();

            Console.WriteLine("1,000 objects created and are now 'out of scope'.");
            Console.WriteLine("They should be garbage collected... but they won't be.");
            Console.WriteLine("\nRunning GC.Collect() to try and clean up...");

            // נכריח את ה-GC לרוץ כדי להוכיח שהאובייקטים לא נאספים
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            Console.WriteLine("\nGC run complete. Take Snapshot #2 now!");
            Console.WriteLine("Press any key to exit.");
            Console.ReadKey();
        }

        static void CreateLeakingObjects()
        {
            for (int i = 0; i < 1000; i++)
            {
                // יוצרים אובייקט. המשתנה 'sub' יוצא מ-Scope מיד.
                // במצב רגיל, האובייקט הזה אמור להיות זבל (Garbage).
                Subscriber sub = new Subscriber();
            }
        }
    }
}