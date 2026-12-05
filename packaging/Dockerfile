FROM busybox:1.37.0-uclibc@sha256:7aa3d3c53cc1ed823c6a5967ebaac87700a5b0766af45ff599dbca3506c8b072 AS probe

# Match the Chronicle client pulled in by the app's Cratis package, not the Aspire package.
FROM cratis/chronicle:19.208.0@sha256:de3f6c19103d1926dc9f0f7a40393cfeec41ad070fc18982fe7862061e1ef20c AS chronicle
COPY --from=probe /bin/busybox /bin/busybox
USER 1654:1654

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled-extra@sha256:af3e4bec9db59cf0117f2b3de1b53d9abd45ca892366712b97729ed8385c2021 AS app
WORKDIR /app
COPY --from=probe /bin/busybox /bin/busybox
COPY artifacts/publish/linux-x64/ ./
COPY --chmod=0755 artifacts/publish/linux-x64/ForeverAtlas ./ForeverAtlas
USER 1654:1654
RUN ["/bin/busybox", "test", "-s", "/app/wwwroot/index.html"]
EXPOSE 8080
ENTRYPOINT ["./ForeverAtlas"]
