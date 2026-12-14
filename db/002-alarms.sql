-- Runs once, when the data volume is empty.

create table alarms (
    vehicle_id       text not null,
    measurement_time timestamptz not null,
    -- Which rule fired. One table and one topic carry every alarm type.
    type             text not null,
    -- What the rule saw and what it compared against.
    value            double precision not null,
    threshold        double precision not null,
    lat              double precision not null,
    lon              double precision not null,
    -- At-least-once delivery can replay a message; this turns the replay into a no-op.
    primary key (vehicle_id, measurement_time, type)
);

-- The interface reads the most recent alarms first.
create index on alarms (measurement_time desc);
