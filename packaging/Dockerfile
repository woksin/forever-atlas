FROM busybox:1.37.0-uclibc@sha256:7aa3d3c53cc1ed823c6a5967ebaac87700a5b0766af45ff599dbca3506c8b072 AS probe

# Match the Chronicle kernel version pinned in the development app host.
FROM cratis/chronicle:19.224.3@sha256:1d84285570f8772dc7edbc5a33afe95e6c85fd4263a108ba1d0b9837573cf595 AS chronicle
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
