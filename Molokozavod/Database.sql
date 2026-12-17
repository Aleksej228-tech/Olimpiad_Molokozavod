


drop table if exists batches cascade;
drop table if exists statuses cascade;
drop table if exists products cascade;

create table products (product_id serial primary key, product_name varchar(50) not null unique, shelf_life_hours int not null check (shelf_life_hours > 0), is_raw_material boolean not null, stock_quantity numeric(9,2) not null default 0 check (stock_quantity >= 0));
create table statuses (status_id serial primary key, status_name varchar(30) not null unique);
create table batches (batch_id serial primary key, product_id int not null references products(product_id), status_id int not null references statuses(status_id), production_datetime timestamp not null default now(), raw_batch_id int references batches(batch_id), raw_quantity numeric(9,2) not null check (raw_quantity > 0), volume numeric(9,2) not null check (volume > 0));
insert into products(product_name,shelf_life_hours,is_raw_material,stock_quantity) values ('Молоко цельное',36,true,100),('Молоко пакетированное',36,false,0),('Ряженка',72,false,0),('Снежок',48,false,0),('Топленое молоко',120,false,0) on conflict do nothing;
insert into statuses(status_name) values ('Произведено'),('Реализовано'),('На переработке'),('Переработано'),('На утилизации'),('Утилизировано') on conflict do nothing;
create or replace function create_batch(p_product_id int,p_raw_batch_id int,p_raw_quantity numeric) returns int language plpgsql as $$ declare v_volume numeric; v_raw_product int; v_status int; v_new_id int; begin select product_id into v_raw_product from batches where batch_id=p_raw_batch_id for update; if v_raw_product is null then raise exception 'Партия сырья не найдена'; end if; if p_raw_quantity > (select volume-coalesce((select sum(raw_quantity) from batches where raw_batch_id=p_raw_batch_id),0) from batches where batch_id=p_raw_batch_id) then raise exception 'Недостаточно сырья'; end if; v_volume := p_raw_quantity * (case (select product_name from products where product_id=p_product_id) when 'Молоко пакетированное' then 1 when 'Ряженка' then .75 when 'Снежок' then 1.1 when 'Топленое молоко' then .65 else 1 end); select status_id into v_status from statuses where status_name='Произведено'; insert into batches(product_id,status_id,raw_batch_id,raw_quantity,volume) values(p_product_id,v_status,p_raw_batch_id,p_raw_quantity,v_volume) returning batch_id into v_new_id; return v_new_id; end $$;

insert into batches(product_id,status_id,production_datetime,raw_quantity,volume) select p.product_id,s.status_id,now()-interval '2 hours',100,100 from products p cross join statuses s where p.product_name='Молоко цельное' and s.status_name='Произведено' and not exists(select 1 from batches);