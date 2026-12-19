using System.Runtime.InteropServices;
using static System.Runtime.InteropServices.CallingConvention;

namespace NullEvidence.Services.Query;

internal static class SqliteNative
{
    private const string Library = "e_sqlite3";
    [UnmanagedFunctionPointer(Cdecl)]
    internal delegate int Authorizer(nint state, int action, nint first, nint second, nint database, nint source);
    [UnmanagedFunctionPointer(Cdecl)]
    internal delegate int Progress(nint state);

    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_set_authorizer(nint db, Authorizer callback, nint state);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern void sqlite3_progress_handler(nint db, int interval, Progress? callback, nint state);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern void sqlite3_interrupt(nint db);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_limit(nint db, int category, int limit);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_prepare_v2(nint db, nint sql, int length, out nint statement, out nint tail);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_stmt_readonly(nint statement);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_step(nint statement);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_finalize(nint statement);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern nint sqlite3_errmsg(nint db);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_column_count(nint statement);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern nint sqlite3_column_name(nint statement, int column);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern nint sqlite3_column_table_name(nint statement, int column);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern nint sqlite3_column_origin_name(nint statement, int column);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_column_type(nint statement, int column);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern nint sqlite3_column_text(nint statement, int column);
    [DllImport(Library, CallingConvention = Cdecl)] internal static extern int sqlite3_column_bytes(nint statement, int column);
}
