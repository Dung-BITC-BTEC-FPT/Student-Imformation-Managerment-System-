using Sims.Academics;
using Sims.Infrastructure;

namespace Sims.Tests;

internal sealed class CsvTestRepositories
{
    internal CsvTestRepositories(string directory)
    {
        var store = new CsvAcademicStore(directory);
        var queries = new CsvAcademicQueries(store);
        Catalog = new CsvAcademicRepository(store, queries, TimeProvider.System);
        Terms = new CsvTermRepository(store, queries);
        Classes = new CsvClassRepository(store, queries);
        Sections = new CsvSectionRepository(store, queries, Classes, Catalog);
        Schedule = new CsvScheduleRepository(store, queries);
    }

    internal IAcademicRecords Catalog { get; }
    internal ITermRecords Terms { get; }
    internal IClassRecords Classes { get; }
    internal ISectionRecords Sections { get; }
    internal IScheduleRecords Schedule { get; }
}
