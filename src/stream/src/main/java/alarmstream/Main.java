package alarmstream;

import java.util.List;
import java.util.Properties;
import org.apache.kafka.streams.KafkaStreams;
import org.apache.kafka.streams.StreamsConfig;
import org.apache.kafka.streams.errors.LogAndContinueExceptionHandler;

/** The only place that reads the environment and talks to the broker. */
public final class Main {

    public static void main(String[] args) {
        var settings = StreamSettings.from(System.getenv());
        var rules = List.<AlarmRule>of(new SpeedLimitRule(settings.speedLimit()));

        var properties = new Properties();
        properties.put(StreamsConfig.APPLICATION_ID_CONFIG, settings.applicationId());
        properties.put(StreamsConfig.BOOTSTRAP_SERVERS_CONFIG, settings.bootstrapServers());
        // Without this one message that fails to parse stops the whole service.
        properties.put(StreamsConfig.DESERIALIZATION_EXCEPTION_HANDLER_CLASS_CONFIG,
                LogAndContinueExceptionHandler.class.getName());

        var streams = new KafkaStreams(AlarmTopology.build(settings, rules), properties);

        // Leaves the consumer group on stop instead of waiting for the session to time out.
        Runtime.getRuntime().addShutdownHook(new Thread(streams::close));

        streams.start();
    }
}
