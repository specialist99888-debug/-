FROM debian:bookworm-slim
WORKDIR /pine
RUN apt-get update && apt-get install -y --no-install-recommends libgcc-s1 libstdc++6 zlib1g libatomic1 libunwind8 libicu72 libssl3 libcurl4 ca-certificates && apt-get clean \
    && groupadd --gid 10001 north && useradd --system --uid 10001 --gid north --create-home --home-dir /home/north --shell /usr/sbin/nologin north
COPY North /pine/North
ADD world.tar.gz /pine/world/
RUN chmod -R a+rX,go-w /pine/world && chmod 0555 /pine/North /pine/world/PineWorld.x86_64 \
    && find /pine/world -name '*.so' -exec chmod 0555 {} + && ldd /pine/world/UnityPlayer.so
USER north
ENV USER=north LOGNAME=north HOME=/home/north LANG=C.UTF-8 GOMAXPROCS=2 GOMEMLIMIT=60MiB NORTH_PUBLIC=1
ENTRYPOINT ["/pine/North"]
