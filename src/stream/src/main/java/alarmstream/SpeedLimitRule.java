package alarmstream;

import java.util.Optional;

/** Fires when the measured speed is above the limit. The limit is given, never read here. */
public record SpeedLimitRule(double limit) implements AlarmRule {

    public static final String TYPE = "SPEED_LIMIT";

    @Override
    public Optional<Alarm> evaluate(Measurement measurement) {
        if (measurement.speed() <= limit) {
            return Optional.empty();
        }

        return Optional.of(new Alarm(
                measurement.vehicleId(),
                measurement.measurementTime(),
                TYPE,
                measurement.speed(),
                limit,
                measurement.lat(),
                measurement.lon()));
    }
}
