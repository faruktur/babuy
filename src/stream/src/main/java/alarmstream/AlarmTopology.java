package alarmstream;

import java.util.List;
import java.util.Optional;
import org.apache.kafka.common.serialization.Serdes;
import org.apache.kafka.streams.StreamsBuilder;
import org.apache.kafka.streams.Topology;
import org.apache.kafka.streams.kstream.Consumed;
import org.apache.kafka.streams.kstream.Produced;

public final class AlarmTopology {

    private AlarmTopology() {
    }

    /**
     * Every rule sees every measurement, and each alarm it returns goes to the output topic.
     * The key stays the vehicle id, so no repartitioning happens and one vehicle's alarms keep
     * their order.
     */
    public static Topology build(StreamSettings settings, List<AlarmRule> rules) {
        var builder = new StreamsBuilder();

        builder.stream(settings.inputTopic(),
                        Consumed.with(Serdes.String(), new JsonSerde<>(Measurement.class)))
                .flatMapValues(measurement -> rules.stream()
                        .map(rule -> rule.evaluate(measurement))
                        .flatMap(Optional::stream)
                        .toList())
                .to(settings.outputTopic(),
                        Produced.with(Serdes.String(), new JsonSerde<>(Alarm.class)));

        return builder.build();
    }
}
