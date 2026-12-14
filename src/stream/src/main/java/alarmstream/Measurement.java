package alarmstream;

/**
 * The measurement as it arrives on the input topic. The services share a topic, not a class;
 * this is the stream's own copy of the contract.
 *
 * <p>measurementTime stays a string: the rules do no time arithmetic, and passing it through
 * untouched keeps the value identical to what the device sent.
 */
public record Measurement(
        String vehicleId,
        double lat,
        double lon,
        double speed,
        String measurementTime) {
}
