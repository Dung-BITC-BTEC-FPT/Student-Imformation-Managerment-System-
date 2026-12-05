using Sims.Academics;

namespace Sims.Infrastructure;

internal static class CsvClassJournal
{
    internal static string PathFor(CsvAcademicStore store) => store.Writes.LockPath + ".pending-class";

    internal static void Recover(CsvAcademicStore store)
    {
        if (!File.Exists(PathFor(store)))
            return;
        var content = File.ReadAllBytes(PathFor(store));
        if (content.Length == 16)
        {
            var id = new Guid(content);
            if (!store.Classes.Read().Any(item => item.Id == id))
                store.ClassEnrollments.Replace(store.ClassEnrollments.Read().Where(item => item.ClassId != id));
        }
        File.Delete(PathFor(store));
    }
}
