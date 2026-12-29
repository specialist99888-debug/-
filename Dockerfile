FROM debian:bookworm-slim
WORKDIR /pine
RUN apt-get update && apt-get install -y --no-install-recommends libgcc-s1 libstdc++6 zlib1g libatomic1 ca-certificates && apt-get clean
COPY North /pine/North
ADD world.tar.gz /pine/world/
RUN chmod 0555 /pine/North /pine/world/PineWorld.x86_64 && mkdir -p /home/north && chown 10001:10001 /home/north
USER 10001:10001
ENV HOME=/home/north GOMAXPROCS=2 GOMEMLIMIT=60MiB NORTH_PUBLIC=1
ENTRYPOINT ["/pine/North"]
