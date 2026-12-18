FROM maven:3.9-eclipse-temurin-17 AS build
WORKDIR /src
COPY pom.xml .
RUN mvn -q dependency:go-offline
COPY src ./src
# Tests run here, so a broken topology fails the build.
RUN mvn -q package

FROM eclipse-temurin:17-jre
WORKDIR /app
COPY --from=build /src/target/alarm-stream.jar app.jar

# Metrics without touching the application: the agent reads the JVM's own counters and the
# Kafka client's metric registry, which is where the Streams numbers already are. Pinned,
# because an agent that changes metric names silently breaks every dashboard built on them.
ARG OTEL_AGENT_VERSION=2.34.0
ADD https://github.com/open-telemetry/opentelemetry-java-instrumentation/releases/download/v${OTEL_AGENT_VERSION}/opentelemetry-javaagent.jar /app/opentelemetry-javaagent.jar

ENTRYPOINT ["java", "-javaagent:/app/opentelemetry-javaagent.jar", "-jar", "app.jar"]
