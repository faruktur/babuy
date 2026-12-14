package alarmstream;

import java.util.Optional;

/** One rule over one measurement. A new alarm type is a new implementation, nothing else. */
public interface AlarmRule {

    Optional<Alarm> evaluate(Measurement measurement);
}
