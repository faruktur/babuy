package alarmstream;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertTrue;

import java.util.List;
import java.util.Properties;
import org.apache.kafka.common.serialization.Serdes;
import org.apache.kafka.streams.StreamsConfig;
import org.apache.kafka.streams.TestInputTopic;
import org.apache.kafka.streams.TestOutputTopic;
import org.apache.kafka.streams.TopologyTestDriver;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.Test;

/** Runs the topology in memory; no broker involved. */
class AlarmTopologyTest {

    private static final String INPUT = "vehicle-measurements";
    private static final String OUTPUT = "vehicle-alarms";

    private TopologyTestDriver driver;
    private TestInputTopic<String, Measurement> input;
    private TestOutputTopic<String, Alarm> output;

    private void startWithSpeedLimit(double limit) {
        var settings = new StreamSettings("test", "dummy:9092", INPUT, OUTPUT, limit);
        var properties = new Properties();
        properties.put(StreamsConfig.APPLICATION_ID_CONFIG, settings.applicationId());
        properties.put(StreamsConfig.BOOTSTRAP_SERVERS_CONFIG, settings.bootstrapServers());

        driver = new TopologyTestDriver(
                AlarmTopology.build(settings, List.of(new SpeedLimitRule(limit))), properties);

        input = driver.createInputTopic(INPUT,
                Serdes.String().serializer(), new JsonSerde<>(Measurement.class).serializer());
        output = driver.createOutputTopic(OUTPUT,
                Serdes.String().deserializer(), new JsonSerde<>(Alarm.class).deserializer());
    }

    @AfterEach
    void close() {
        if (driver != null) {
            driver.close();
        }
    }

    private static Measurement at(double speed) {
        return new Measurement("veh-00042", 41.015, 28.979, speed, "2026-12-08T10:15:00+03:00");
    }

    @Test
    void speedAboveTheLimitProducesAnAlarm() {
        startWithSpeedLimit(120);

        input.pipeInput("veh-00042", at(137));

        var record = output.readRecord();
        // The key is untouched, so the alarms of one vehicle stay in order.
        assertEquals("veh-00042", record.key());
        assertEquals(
                new Alarm("veh-00042", "2026-12-08T10:15:00+03:00", "SPEED_LIMIT", 137, 120, 41.015, 28.979),
                record.value());
    }

    @Test
    void speedOnTheLimitProducesNothing() {
        startWithSpeedLimit(120);

        input.pipeInput("veh-00042", at(120));

        assertTrue(output.isEmpty());
    }

    @Test
    void theLimitComesFromTheSettings() {
        startWithSpeedLimit(50);

        input.pipeInput("veh-00042", at(60));

        assertEquals(50, output.readValue().threshold());
    }
}
