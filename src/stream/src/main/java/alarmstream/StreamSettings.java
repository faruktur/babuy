package alarmstream;

import java.util.Map;

/**
 * Everything the topology needs from outside. Values are read once, at the edge, and handed
 * in; nothing below this class looks at the environment.
 */
public record StreamSettings(
        String applicationId,
        String bootstrapServers,
        String inputTopic,
        String outputTopic,
        double speedLimit) {

    public static StreamSettings from(Map<String, String> environment) {
        return new StreamSettings(
                value(environment, "APPLICATION_ID", "alarm-stream"),
                value(environment, "KAFKA_BOOTSTRAP", "localhost:29092"),
                value(environment, "INPUT_TOPIC", "vehicle-measurements"),
                value(environment, "OUTPUT_TOPIC", "vehicle-alarms"),
                Double.parseDouble(value(environment, "SPEED_LIMIT", "120")));
    }

    private static String value(Map<String, String> environment, String key, String fallback) {
        var value = environment.get(key);
        return value == null || value.isBlank() ? fallback : value;
    }
}
