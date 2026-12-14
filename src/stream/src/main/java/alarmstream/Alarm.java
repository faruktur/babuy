package alarmstream;

/**
 * What is written to the alarm topic. Every alarm type uses this shape: {@code type} says
 * which rule fired, {@code value} and {@code threshold} say why, so a new rule needs no new
 * topic and no change in the consumers.
 */
public record Alarm(
        String vehicleId,
        String measurementTime,
        String type,
        double value,
        double threshold,
        double lat,
        double lon) {
}
