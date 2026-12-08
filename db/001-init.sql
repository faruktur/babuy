-- Runs once, when the data volume is empty.
create extension if not exists timescaledb;

create table measurements (
    vehicle_id       text not null,
    measurement_time timestamptz not null,
    lat              double precision not null,
    lon              double precision not null,
    speed            double precision not null,
    -- At-least-once delivery can replay a message; this turns the replay into a no-op.
    -- A hypertable key has to contain the partitioning column.
    primary key (vehicle_id, measurement_time)
);

select create_hypertable('measurements', by_range('measurement_time'));
