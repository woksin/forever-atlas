using Microsoft.AspNetCore.Http;

namespace ForeverAtlas.Specs.Infrastructure.for_ShellCaching;

public class when_choosing_how_long_a_file_is_kept : Specification
{
    [Theory]
    [InlineData("/index.html")]
    [InlineData("/")]
    [InlineData("/favicon.svg")]
    [InlineData("/assets-overview")]
    public void should_check_with_the_server_when_the_name_stays_the_same_between_versions(string path) =>
        ShellCaching.For(new PathString(path)).ShouldEqual(ShellCaching.Revalidate);

    [Fact]
    public void should_keep_a_file_that_has_a_content_hash_in_its_name() =>
        ShellCaching.For(new PathString("/assets/index-BAhX5XmV.js")).ShouldEqual(ShellCaching.Immutable);

    [Theory]
    [InlineData("/index.html")]
    [InlineData("/assets/index-BAhX5XmV.js")]
    public void should_leave_a_no_store_from_an_earlier_boundary_alone(string path)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        http.Response.Headers.CacheControl = "no-store";

        ShellCaching.Apply(http);

        http.Response.Headers.CacheControl.ToString().ShouldEqual("no-store");
    }
}
