using System.Net;
using System.Text.Json;
using ForeverAtlas.Diagnostics.Crashes.Reports;

namespace ForeverAtlas.Specs.Diagnostics.Crashes.Reports;

public class when_crash_report_storage_is_unavailable
{
    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(JsonException))]
    public void should_return_service_unavailable_without_storage_details(Type failureType)
    {
        const string storageDetail = "private local path";
        var storageFailure = (Exception)Activator.CreateInstance(failureType, storageDetail)!;

        var failure = Catch.Exception(() => CrashReportAvailability.Write(() => throw storageFailure));
        var handled = new CrashReportStoreResponses().TryMap(failure!, out var response);

        handled.ShouldBeTrue();
        response!.StatusCode.ShouldEqual(HttpStatusCode.ServiceUnavailable);
        failure!.ToString().Contains(storageDetail, StringComparison.Ordinal).ShouldBeFalse();
    }
}
